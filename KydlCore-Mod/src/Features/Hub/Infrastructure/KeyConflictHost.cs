// KeyConflictHost.cs - KydlCore 1.3.0 (user 2026-12-19): shows the key conflict window when a world is entered.

using System.Collections.Generic;
using System.IO;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using KydlCore.Presentation.Hub;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     Every frame (PluginTicks): in the frame the local player appears (a world was entered) it scans the key settings
///     of every loaded plugin and opens <see cref="KeyConflictWindow" /> when a KydlDev key is the same shortcut as
///     another key and the player did not choose "do not remind me" for exactly these conflicts.
/// </summary>
internal static class KeyConflictHost
{
    private const string DismissedFile = "key-conflicts-dismissed.txt";
    private static bool _hadPlayer;

    /// <summary>
    ///     Called every frame. Expected outcome: true when the window was opened in this frame.
    /// </summary>
    internal static bool Tick()
    {
        bool has = Player.m_localPlayer != null;
        bool opened = false;
        if (!_hadPlayer && has)
        {
            List<KeyConflict> conflicts = KeyConflictRules.Visible(KeyConflictRules.Find(KeyScan.Collect()),
                ReadDismissed());
            if (KeyConflictRules.ShouldShow(false, true, conflicts.Count))
            {
                ModLog.Info($"KeyConflictHost: {conflicts.Count} key conflict(s) at world entry, window opened");
                KeyConflictWindow.Open();
                opened = true;
            }
            else
            {
                ModLog.Verbose($"KeyConflictHost.Tick: world entered, no window ({conflicts.Count} conflict(s))");
            }
        }

        _hadPlayer = has;

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyConflictHost.Tick", CoreLog.Brief, $"KeyConflictHost.Tick: returns {opened}");
        }

        return opened;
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
