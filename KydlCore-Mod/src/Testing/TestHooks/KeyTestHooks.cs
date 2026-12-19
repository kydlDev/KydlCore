// KeyTestHooks.cs - KydlCore 1.3.0: hooks that run KyKey in game (a lab key, real key presses, the Use block)

using System;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     KydlCore 1.3.0: hooks for the lab test of <see cref="KyKey" />. KydlCore binds no key of its own, so the lab
///     binds one (Lab / Lab Key = F14, marked <see cref="KyKey.BlockingVanillaUse" />) in a config file of its own under
///     BepInEx\cache\KydlCore, never in a player's cfg. The Use block is proven on a real door: the game's own
///     <c>Player.Interact</c> (the method the patch sits on) is called from an Update, with the key held and not held.
/// </summary>
internal static class KeyTestHooks
{
    private const KeyCode LabKeyCode = KeyCode.F14; // no other mod in the lab profile binds it (F8 toggles things in several)

    private static readonly MethodInfo Interact =
        AccessTools.Method(typeof(Player), "Interact", new[] { typeof(GameObject), typeof(bool), typeof(bool) });

    private static ConfigFile _labConfig;
    private static KyKey _labKey;

    /// <summary>
    ///     Binds the lab key once, starts the per-frame watch on it and resets its count. Returns "key &lt;id&gt;
    ///     (&lt;shown&gt;)".
    /// </summary>
    [TestHook("kc.keyBind")]
    private static string KeyBind()
    {
        EnsureLabKey();
        KeyWatch.Begin(_labKey);
        string result = $"key {_labKey.Id} ({_labKey.Label()})";
        ModLog.Verbose($"KeyTestHooks.KeyBind: returns {result}");
        return result;
    }

    /// <summary>The lab key (null until it is bound).</summary>
    internal static KyKey LabKey => _labKey;

    /// <summary>The lab's own config file (null until the lab key is bound).</summary>
    internal static ConfigFile LabConfig => _labConfig;

    /// <summary>Binds the lab key once. Expected outcome: the lab key and its config file exist afterwards.</summary>
    internal static void EnsureLabKey()
    {
        if (_labKey == null)
        {
            string path = ModCache.File("KydlCore", "lab-key.cfg");
            File.Delete(path); // the lab's own file: a key saved by an earlier build must not win over the default
            _labConfig = new ConfigFile(path, false);
            _labKey = KyKey.Bind(_labConfig, "Lab", "Lab Key", new KeyboardShortcut(LabKeyCode),
                "KydlCore lab test key").BlockingVanillaUse();
        }

        ModLog.Verbose($"KeyTestHooks.EnsureLabKey: lab key {_labKey.Id}");
    }

    /// <summary>How many times the watch saw the lab key go down since kc.keyBind: "presses N".</summary>
    [TestHook("kc.keyPresses")]
    private static string KeyPresses()
    {
        string result = $"presses {KeyWatch.Presses}";
        ModLog.Verbose($"KeyTestHooks.KeyPresses: returns {result}");
        return result;
    }

    /// <summary>
    ///     What the watch saw in its last Update: "held True, useBlocked True" while the lab key is held and marked
    ///     as blocking the game's Use.
    /// </summary>
    [TestHook("kc.keyHeld")]
    private static string KeyHeld()
    {
        string result = KeyWatch.Seen;
        ModLog.Verbose($"KeyTestHooks.KeyHeld: returns {result}");
        return result;
    }

    /// <summary>
    ///     op "interact": in the next Update the local player uses the nearest door (within 8 m) through
    ///     <c>Player.Interact</c>, the patched method; returns "interact queued". op "state": "door open" or "door
    ///     closed". Returns "no door" when none is near.
    /// </summary>
    [TestHook("kc.doorUse")]
    private static string DoorUse(string op)
    {
        Player player = Player.m_localPlayer;
        Door door = NearestDoor(player);
        if (door == null)
        {
            ModLog.Warn($"KeyTestHooks.DoorUse({op}): no door within 8 m of the player");
            return "no door";
        }

        string result;
        if (string.Equals(op, "interact", StringComparison.OrdinalIgnoreCase))
        {
            KeyWatch.RunInUpdate(() => Use(player, door));
            result = "interact queued";
        }
        else
        {
            int state = door.GetComponent<ZNetView>().GetZDO().GetInt(ZDOVars.s_state);
            result = state == 0 ? "door closed" : "door open";
        }

        ModLog.Verbose($"KeyTestHooks.DoorUse({op}): {door.name} returns {result}");
        return result;
    }

    private static void Use(Player player, Door door)
    {
        try
        {
            Interact.Invoke(player, new object[] { door.gameObject, false, false });
            ModLog.Verbose($"KeyTestHooks.Use: Player.Interact on {door.name} done ({KeyWatch.Seen})");
        }
        catch (Exception e)
        {
            ModLog.Warn($"KeyTestHooks.Use: Player.Interact on {door.name} threw {e.GetType().Name}: {e.Message}");
        }
    }

    private static Door NearestDoor(Player player)
    {
        Door best = null;
        float bestSqr = 64f;
        Door[] doors = UnityEngine.Object.FindObjectsByType<Door>(FindObjectsSortMode.None);
        for (int i = 0; player != null && i < doors.Length; i++)
        {
            float sqr = (doors[i].transform.position - player.transform.position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = doors[i];
            }
        }

        return best;
    }
}
