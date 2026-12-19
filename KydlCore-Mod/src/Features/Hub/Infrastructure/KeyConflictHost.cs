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
            List<KeyConflict> conflicts = KeyConflictRules.Find(KeyScan.Collect());
            string signature = KeyConflictRules.Signature(conflicts);
            if (KeyConflictRules.ShouldShow(false, true, signature, ReadDismissed()))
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
        ModLog.Every("KeyConflictHost.Tick", CoreLog.Brief, $"KeyConflictHost.Tick: returns {opened}");
        return opened;
    }

    /// <summary>Remembers "do not remind me" for these conflicts. Expected outcome: the signature is stored.</summary>
    internal static void Dismiss(string signature)
    {
        File.WriteAllText(ModCache.File(Bootstrap.Plugin.ModName, DismissedFile), signature ?? string.Empty);
        ModLog.Info($"KeyConflictHost.Dismiss: not reminding again about '{signature}'");
    }

    private static string ReadDismissed()
    {
        string path = ModCache.File(Bootstrap.Plugin.ModName, DismissedFile);
        string text = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        ModLog.Verbose($"KeyConflictHost.ReadDismissed: returns '{text}'");
        return text;
    }
}
