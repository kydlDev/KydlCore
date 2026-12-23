// GameKeyScan.cs - The keys the game itself uses now, as the player set them in the game's own settings.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KydlCore.Features.Hub.Domain;
using UnityEngine;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     The keys the game itself uses now (<see cref="GameKeyRules.All" />), as the player set them in the game's own
///     settings.
/// </summary>
internal static class GameKeyScan
{
    /// <summary>The names of all keyboard keys and mouse buttons.</summary>
    internal static string[] KeyNames { get; } = Enum.GetValues(typeof(KeyCode)).Cast<KeyCode>()
        .Where(k => k != KeyCode.None && k < KeyCode.JoystickButton0).Select(k => k.ToString()).Distinct().ToArray();

    /// <summary>
    ///     Adds one owner for every control of the game that has a key. Expected outcome: the number added, 0 before
    ///     the game has set up its controls.
    /// </summary>
    internal static int AddTo(List<KeyOwner> owners)
    {
        int before = owners.Count;
        ZInput input = ZInput.instance;
        foreach (GameKey control in input == null ? new GameKey[0] : GameKeyRules.All)
        {
            string key = GameKeyRules.KeyOf(input.GetButtonDef(control.Button)?.GetActionPath(), KeyNames);
            if (key != null)
            {
                owners.Add(new KeyOwner($"{GameKeyRules.GameName}/{control.Label}", GameKeyRules.GameName,
                    KyKeyRules.Key(key, null), false, null, control.Situation)
                {
                    Button = control.Button
                });
            }
        }

        ModLog.Verbose($"GameKeyScan.AddTo: returns {owners.Count - before} control(s) of the game");
        return owners.Count - before;
    }
}
