// KeyObserver.cs - KydlCore 1.3.0 (user 2026-12-19): finds keys that two plugins read in the same frame. Off by
// default (a dev-only switch); when on, one cheap postfix on Input.GetKeyDown runs and does work only for a key that is
// really down (a few per second), with a cap on the stack walks. Pairs are stored for the next game start.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using KydlCore.Integrations.Harmony;
using UnityEngine;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     The observed layer of the key conflict check. It cannot tell what a plugin DOES with a key, only that two
///     plugins asked for the same key down in one frame, so the window shows such a pair as a likely clash. Pressing a
///     key that nothing reads costs nothing.
/// </summary>
internal static class KeyObserver
{
    private const string StoreFile = "observed-key-clashes.txt";
    private const int WalksPerSecond = 30;
    private const int MaxFrames = 8;

    private const string OffFile = "observer-off.txt";
    private const string OurPrefix = "com.kydldev.";

    private static readonly KeyReadLog Reads = new();
    private static Dictionary<Assembly, PluginRef> _plugins;
    private static float _windowStart;
    private static int _walks;

    /// <summary>
    ///     On by default. It stops when the file BepInEx\cache\KydlCore\keys\observer-off.txt exists at game start
    ///     (create an empty one; delete it to start again).
    /// </summary>
    internal static bool Enabled
    {
        get
        {
            bool on = !File.Exists(KeyFiles.Path(OffFile));

            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyObserver.Enabled", CoreLog.Brief, $"KeyObserver.Enabled: returns {on}");
            }

            return on;
        }
    }

    /// <summary>Applies the patch when the switch is on. Expected outcome: true when the patch is live.</summary>
    internal static bool Install()
    {
        bool live = false;
        if (Enabled)
        {
            foreach (string line in ReadStored())
            {
                Reads.Remember(line);
            }

            KeyObserverPatch.Apply();
            live = true;
        }

        ModLog.Verbose($"KeyObserver.Install: returns {live} ({(live ? "running" : "stopped by observer-off.txt")})");
        return live;
    }

    /// <summary>The stored pairs, one "Key|ModA|ModB" line each. Expected outcome: a list, empty for none.</summary>
    internal static List<ObservedClash> Stored()
    {
        var list = new List<ObservedClash>();
        foreach (string line in ReadStored())
        {
            ObservedClash clash = KeyReadLog.Parse(line);
            if (clash != null)
            {
                list.Add(clash);
            }
        }

        ModLog.Verbose($"KeyObserver.Stored: returns {list.Count} pair(s)");
        return list;
    }

    private static string[] ReadStored()
    {
        string path = KeyFiles.Path(StoreFile);
        string[] lines = File.Exists(path) ? File.ReadAllLines(path) : new string[0];
        ModLog.Verbose($"KeyObserver.ReadStored: returns {lines.Length} line(s)");
        return lines;
    }

    /// <summary>
    ///     Called by the patch after every Input.GetKeyDown that returned true. Expected outcome: the pair is stored
    ///     when two plugins read the key in the same frame.
    /// </summary>
    internal static void OnKeyDown(KeyCode key)
    {
        if (!MayWalk())
        {
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyObserver.OnKeyDown", CoreLog.Brief,
                    $"KeyObserver.OnKeyDown({key}): over the walk cap");
            }

            return;
        }

        string context = null;
        PluginRef plugin = CallerPlugin(out context);
        if (plugin != null)
        {
            Reads.Record(Time.frameCount, key.ToString(), plugin.Name, context, plugin.Ours).ForEach(Report);
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyObserver.OnKeyDown:walk", CoreLog.Brief,
                $"KeyObserver.OnKeyDown({key}): caller {plugin?.Name ?? "unknown"}, situation {context ?? "none"}");
        }
    }

    private static void Report(ObservedClash clash)
    {
        ModLog.Warn($"KeyObserver: {clash.ModA} and {clash.ModB} both read {clash.Key} in the same frame" +
                    $" ({clash.ContextA ?? "update loop"} / {clash.ContextB ?? "update loop"})");
        File.AppendAllText(KeyFiles.Path(StoreFile), clash.Line + Environment.NewLine);
    }

    // at most WalksPerSecond stack walks per real second
    private static bool MayWalk()
    {
        float now = Time.realtimeSinceStartup;
        if (now - _windowStart >= 1f)
        {
            _windowStart = now;
            _walks = 0;
        }

        bool allowed = _walks < WalksPerSecond;
        if (allowed)
        {
            _walks++;
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyObserver.MayWalk", CoreLog.Brief,
                $"KeyObserver.MayWalk: returns {allowed} ({_walks} walk(s))");
        }

        return allowed;
    }

    // the first frame above the patch that belongs to a loaded plugin's assembly; the situation is the game class
    // further up the stack (a Harmony-patched game method shows up as DMD<Class::Method>)
    private static PluginRef CallerPlugin(out string context)
    {
        _plugins ??= PluginAssemblies();
        PluginRef found = null;
        context = null;
        StackFrame[] frames = FramesAbove();
        int last = Math.Min(frames.Length, MaxFrames);
        for (int i = 0; i < last; i++)
        {
            MethodBase method = frames[i].GetMethod();
            if (found == null)
            {
                found = PluginOf(method);
            }
            else
            {
                context ??= SituationOf(method);
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyObserver.CallerPlugin", CoreLog.Brief,
                $"KeyObserver.CallerPlugin: returns {found?.Name ?? "none"} (situation {context ?? "none"})");
        }

        return found;
    }

    private static StackFrame[] FramesAbove()
    {
        const int ownFrames = 3; // this method, CallerPlugin and OnKeyDown
        StackFrame[] frames = new StackTrace(ownFrames, false).GetFrames() ?? new StackFrame[0];
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyObserver.FramesAbove", CoreLog.Brief,
                $"KeyObserver.FramesAbove: returns {frames.Length} frame(s)");
        }

        return frames;
    }

    // the loaded plugin a method belongs to, or null (the game, Unity, a patched method)
    private static PluginRef PluginOf(MethodBase method)
    {
        Assembly assembly = method?.DeclaringType?.Assembly;
        PluginRef plugin = null;
        bool known = assembly != null && _plugins.TryGetValue(assembly, out plugin);
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyObserver.PluginOf", CoreLog.Brief,
                $"KeyObserver.PluginOf({method?.Name}): known={known}, returns {plugin?.Name ?? "none"}");
        }

        return plugin;
    }

    // "Smelter" for a method of the game's own class or a patched game method (DMD<Smelter::OnAddFuel>)
    private static string SituationOf(MethodBase method)
    {
        string name = method?.Name ?? string.Empty;
        int sep = name.IndexOf("::", StringComparison.Ordinal);
        string situation = null;
        if (sep > 0)
        {
            int start = Math.Max(name.LastIndexOf('<', sep), name.LastIndexOf(' ', sep)) + 1;
            situation = name.Substring(start, sep - start);
        }
        else if (method?.DeclaringType?.Assembly.GetName().Name == "assembly_valheim")
        {
            situation = method.DeclaringType.Name;
        }
        else
        {
            // neither the game nor a patched game method: no situation
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyObserver.SituationOf", CoreLog.Brief,
                $"KeyObserver.SituationOf({name}): returns {situation ?? "none"}");
        }

        return situation;
    }

    private static Dictionary<Assembly, PluginRef> PluginAssemblies()
    {
        var map = new Dictionary<Assembly, PluginRef>();
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            if (info.Instance != null)
            {
                map[info.Instance.GetType().Assembly] = new PluginRef(info.Metadata.Name,
                    info.Metadata.GUID.StartsWith(OurPrefix, StringComparison.OrdinalIgnoreCase));
            }
        }

        ModLog.Verbose($"KeyObserver.PluginAssemblies: returns {map.Count} plugin assembly(ies)");
        return map;
    }

    private sealed class PluginRef
    {
        internal PluginRef(string name, bool ours)
        {
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyObserver.PluginRef", CoreLog.Brief, $"KeyObserver.PluginRef({name}, ours {ours})");
            }

            Name = name;
            Ours = ours;
        }

        internal string Name { get; }
        internal bool Ours { get; }
    }
}
