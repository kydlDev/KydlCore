// HubKeyFallback.cs - KydlCore 1.3.0 (user 2026-12-19): the hub key moves from F6 to F8 when another plugin uses F6.

using System;
using System.Collections.Generic;
using System.IO;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Features.Hub.Domain;
using UnityEngine;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     Runs once at the start of KydlCore's first frame (every plugin has been loaded and has bound its keys): when the
///     hub key is still the F6 default, another plugin uses F6 and F8 is free, the hub key becomes F8. The move happens
///     once ever (a marker file in the cache folder): a player who changes the key back keeps it.
/// </summary>
internal static class HubKeyFallback
{
    private const string MarkerFile = "hub-key-moved.txt";

    /// <summary>
    ///     Moves the hub key when the rules say so. Expected outcome: the hub key after the call (F6 when nothing had
    ///     to move).
    /// </summary>
    internal static KeyCode Apply()
    {
        HashSet<string> taken = KeyScan.TakenByOthers(Plugin.ModGuid);
        KeyCode result = Apply(taken, KeyFiles.Path(MarkerFile));
        ModLog.Verbose($"HubKeyFallback.Apply: {taken.Count} key(s) taken by others, returns {result}");
        return result;
    }

    /// <summary>
    ///     The same with the keys the other plugins use and the marker file given (the lab passes its own). Expected
    ///     outcome: the hub key after the call.
    /// </summary>
    internal static KeyCode Apply(HashSet<string> taken, string marker)
    {
        if (ModSettings.HubKey == null)
        {
            ModLog.Warn("HubKeyFallback.Apply: the hub key is not bound yet, nothing checked");
            return KeyCode.None;
        }

        bool moved = File.Exists(marker);
        string current = ModSettings.HubKey.Value.ToString();
        string chosen = KeyConflictRules.HubKeyFor(current, moved, taken);
        if (chosen != current)
        {
            ModSettings.HubKey.Value = (KeyCode)Enum.Parse(typeof(KeyCode), chosen);
            File.WriteAllText(marker, $"moved from {current} to {chosen}");
            ModLog.Warn($"HubKeyFallback: another plugin uses {current}, the KY hub key is now {chosen} (change it " +
                        $"in the KydlCore settings)");
        }
        else
        {
            ModLog.Verbose($"HubKeyFallback.Apply: hub key stays {current} (already moved {moved})");
        }

        string finalKey = ModSettings.HubKey.Value.ToString();
        if (taken != null && taken.Contains(finalKey))
        {
            ModLog.Warn($"HubKeyFallback: the KY hub key {finalKey} is also used by another plugin, so one press " +
                        $"does two things. Change it in the key conflict window at world entry or in the KydlCore " +
                        $"settings.");
        }

        return ModSettings.HubKey.Value;
    }
}
