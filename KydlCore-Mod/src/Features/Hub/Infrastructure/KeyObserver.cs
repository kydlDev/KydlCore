// KeyObserver.cs - KydlCore 1.3.0 (user 2026-12-19): finds keys that two plugins read in the same frame. Off by
// default (a dev-only switch); when on, one cheap postfix on Input.GetKeyDown runs and does work only for a key that
// is really down (a few per second), with a cap on the stack walks. Pairs are stored for the next game start.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using BepInEx.Bootstrap;
using KydlCore.Integrations.Harmony;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using UnityEngine;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     The observed layer of the key conflict check. It cannot tell what a plugin DOES with a key, only that two
///     plugins asked for the same key down in one frame, so the window shows such a pair as a likely clash. Pressing
///     a key that nothing reads costs nothing.
/// </summary>
internal static class KeyObserver
{
    private const string StoreFile = "observed-key-clashes.txt";
    private const int WalksPerSecond = 30;
    private const int MaxFrames = 8;

    private const string SwitchFile = "observe-keys.txt";

    /// <summary>
    ///     Dev-only switch: the observer runs when the file BepInEx\cache\KydlCore\observe-keys.txt exists at game
    ///     start (create an empty one; delete it to stop). Not a player setting.
    /// </summary>
    internal static bool Enabled
    {
        get
        {
            bool on = File.Exists(KeyFiles.Path(SwitchFile));
            ModLog.Every("KeyObserver.Enabled", CoreLog.Brief, $"KeyObserver.Enabled: returns {on}");
            return on;
        }
    }

    private static readonly KeyReadLog Reads = new();
    private static Dictionary<Assembly, string> _plugins;
    private static float _windowStart;
    private static int _walks;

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

        ModLog.Verbose($"KeyObserver.Install: returns {live} (switch file {(live ? "found" : "absent")})");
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
            ModLog.Every("KeyObserver.OnKeyDown", CoreLog.Brief, $"KeyObserver.OnKeyDown({key}): over the walk cap");
            return;
        }

        string mod = CallerPlugin();
        if (mod != null)
        {
            foreach (ObservedClash clash in Reads.Record(Time.frameCount, key.ToString(), mod))
            {
                ModLog.Warn($"KeyObserver: {clash.ModA} and {clash.ModB} both read {clash.Key} in the same frame");
                File.AppendAllText(KeyFiles.Path(StoreFile), clash.Line + Environment.NewLine);
            }
        }

        ModLog.Every("KeyObserver.OnKeyDown:walk", CoreLog.Brief,
            $"KeyObserver.OnKeyDown({key}): caller {mod ?? "unknown"}");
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

        if (CoreLog.On)
        {
            CoreLog.Every("KeyObserver.MayWalk", CoreLog.Brief, $"KeyObserver.MayWalk: returns {allowed} ({_walks} walk(s))");
        }

        return allowed;
    }

    // the first frame above the patch that belongs to a loaded plugin's assembly
    private static string CallerPlugin()
    {
        _plugins ??= PluginAssemblies();
        string name = null;
        StackFrame[] frames = new StackTrace(2, false).GetFrames() ?? new StackFrame[0];
        for (int i = 0; i < frames.Length && i < MaxFrames && name == null; i++)
        {
            Assembly assembly = frames[i].GetMethod()?.DeclaringType?.Assembly;
            if (assembly != null)
            {
                _plugins.TryGetValue(assembly, out name);
            }
        }

        ModLog.Every("KeyObserver.CallerPlugin", CoreLog.Brief, $"KeyObserver.CallerPlugin: returns {name ?? "none"}");
        return name;
    }

    private static Dictionary<Assembly, string> PluginAssemblies()
    {
        var map = new Dictionary<Assembly, string>();
        foreach (var info in Chainloader.PluginInfos.Values)
        {
            if (info.Instance != null)
            {
                map[info.Instance.GetType().Assembly] = info.Metadata.Name;
            }
        }

        ModLog.Verbose($"KeyObserver.PluginAssemblies: returns {map.Count} plugin assembly(ies)");
        return map;
    }
}
