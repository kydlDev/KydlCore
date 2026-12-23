// KeyConflictHost.cs - Shows the key conflict window when a world is entered and when a key changed while playing.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using KydlCore.Presentation.Hub;
using UnityEngine;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     Every frame (PluginTicks): in the frame the local player appears (a world was entered) it scans the key settings
///     of every loaded plugin and opens <see cref="KeyConflictWindow" /> when a KydlDev key is the same shortcut as
///     another key and the player did not choose "do not remind me" for exactly these conflicts. After that it looks
///     again when a key was changed (in a config file, the F6 menu or the game's own settings) and no window is open;
///     then only a conflict the player was not told about yet opens the window.
/// </summary>
internal static class KeyConflictHost
{
    private const string DismissedFile = "key-conflicts-dismissed.txt";
    private const float SettleSeconds = 1f;
    private static readonly HashSet<ConfigFile> Watched = new();
    private static readonly HashSet<string> Told = new();
    private static bool _hadPlayer;
    private static float _checkAt;

    // set by config events, which can come from the thread that watches the file
    private static volatile bool _changed;

    /// <summary>
    ///     Called every frame. Expected outcome: true when the window was opened in this frame.
    /// </summary>
    internal static bool Tick()
    {
        bool has = Player.m_localPlayer != null;
        bool opened = false;
        if (has && !_hadPlayer)
        {
            _changed = false;
            _checkAt = 0f;
            Told.Clear();
            Watch();
            opened = Check("world entered");
        }
        else if (has && IsDue(Time.realtimeSinceStartup))
        {
            opened = Check("a key was changed");
        }
        else
        {
            // no player, or no key changed: nothing to look at
        }

        _hadPlayer = has;

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyConflictHost.Tick", CoreLog.Brief, $"KeyConflictHost.Tick: returns {opened}");
        }

        return opened;
    }

    /// <summary>A key was changed somewhere: look again soon.</summary>
    internal static void KeyChanged()
    {
        _changed = true;
        ModLog.Verbose("KeyConflictHost.KeyChanged: the keys are looked at again when no window is open");
    }

    /// <summary>The player sees these conflicts now: they do not open the window again in this world.</summary>
    internal static void Tell(IEnumerable<KeyConflict> conflicts)
    {
        Told.UnionWith(conflicts.Select(KeySharingRules.Signature));
        ModLog.Verbose($"KeyConflictHost.Tell: {Told.Count} conflict(s) told in this world");
    }

    /// <summary>
    ///     Every conflict counts as new again, as after entering a world (tests). Expected outcome: 0 told ones left.
    /// </summary>
    internal static int ForgetTold()
    {
        Told.Clear();
        ModLog.Verbose($"KeyConflictHost.ForgetTold: {Told.Count} told");
        return Told.Count;
    }

    // a change waits until it is a second old and the player has closed every window and the game's menu
    private static bool IsDue(float now)
    {
        if (_changed)
        {
            _changed = false;
            _checkAt = now + SettleSeconds;
        }

        bool due = _checkAt > 0f && now >= _checkAt && !KyWindows.Stack.AnyOpen && !Menu.IsVisible();
        if (due)
        {
            _checkAt = 0f;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyConflictHost.IsDue", CoreLog.Brief, $"KeyConflictHost.IsDue: returns {due}");
        }

        return due;
    }

    private static bool Check(string why)
    {
        List<KeyConflict> conflicts = KeySharingRules.NotTold(
            KeyConflictRules.Visible(KeyConflictRules.Find(KeyScan.Collect()), ReadDismissed()), Told);
        bool open = KeyConflictRules.ShouldShow(false, true, conflicts.Count);
        if (open)
        {
            ModLog.Info($"KeyConflictHost: {conflicts.Count} key conflict(s) ({why}), window opened");
            KeyConflictWindow.Open();
        }

        ModLog.Verbose($"KeyConflictHost.Check: {why}, {conflicts.Count} conflict(s) to tell, returns {open}");
        return open;
    }

    // one listener per config file, for as long as the game runs
    private static void Watch()
    {
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            if (info.Instance != null && Watched.Add(info.Instance.Config))
            {
                info.Instance.Config.SettingChanged += OnSettingChanged;
            }
        }

        ModLog.Verbose($"KeyConflictHost.Watch: {Watched.Count} config file(s) watched for changed keys");
    }

    private static void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        bool key = KeyScan.IsKey(e.ChangedSetting);
        if (key)
        {
            KeyChanged();
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KeyConflictHost.OnSettingChanged: {e.ChangedSetting.Definition.Key} is a key={key}");
        }
    }

    /// <summary>
    ///     Remembers "do not remind me" for these settings (<see cref="KeyConflictRules.DismissKey" /> texts). Expected
    ///     outcome: they are added to the file.
    /// </summary>
    internal static void Dismiss(IEnumerable<string> keys)
    {
        HashSet<string> all = ReadDismissed();
        all.UnionWith(keys ?? new string[0]);
        File.WriteAllLines(KeyFiles.Path(DismissedFile), all);
        ModLog.Info($"KeyConflictHost.Dismiss: not reminding again about {all.Count} setting(s)");
    }

    /// <summary>The settings the player does not want to hear about. Expected outcome: a set, empty for none.</summary>
    internal static HashSet<string> ReadDismissed()
    {
        string path = KeyFiles.Path(DismissedFile);
        var set = new HashSet<string>(File.Exists(path) ? File.ReadAllLines(path) : new string[0]);
        set.Remove(string.Empty);
        ModLog.Verbose($"KeyConflictHost.ReadDismissed: returns {set.Count} setting(s)");
        return set;
    }
}
