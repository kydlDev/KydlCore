// KeyTestHooks.cs - KydlCore 1.3.0: hooks that run KyKey in game (a lab key, real key presses, the Use block)

using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     KydlCore 1.3.0: hooks for the lab test of <see cref="KyKey" />. KydlCore binds no key of its own, so the lab
///     binds one (Lab / Lab Key = F8, marked <see cref="KyKey.BlockingVanillaUse" />) in a config file of its own under
///     BepInEx\cache\KydlCore, never in a player's cfg. The Use block is proven on a real door: the game's own
///     <c>Player.Interact</c> (the method the patch sits on) is called with the key held and not held.
/// </summary>
internal static class KeyTestHooks
{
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
        if (_labKey == null)
        {
            _labConfig = new ConfigFile(ModCache.File("KydlCore", "lab-key.cfg"), false);
            _labKey = KyKey.Bind(_labConfig, "Lab", "Lab Key", new KeyboardShortcut(KeyCode.F8),
                "KydlCore lab test key").BlockingVanillaUse();
        }

        KeyWatch.Begin(_labKey);
        string result = $"key {_labKey.Id} ({_labKey.Label()})";
        ModLog.Verbose($"KeyTestHooks.KeyBind: returns {result}");
        return result;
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
    ///     Is the lab key held now, and does the game's Use stay blocked: "held True, useBlocked True". Returns "no lab
    ///     key" before kc.keyBind.
    /// </summary>
    [TestHook("kc.keyHeld")]
    private static string KeyHeld()
    {
        if (_labKey == null)
        {
            ModLog.Warn("KeyTestHooks.KeyHeld: no lab key yet (call kc.keyBind first)");
            return "no lab key";
        }

        string result = $"held {_labKey.Held()}, useBlocked {KyKey.UseBlocked()}";
        ModLog.Verbose($"KeyTestHooks.KeyHeld: returns {result}");
        return result;
    }

    /// <summary>
    ///     op "interact": the local player uses the nearest door (within 8 m) through <c>Player.Interact</c>, the
    ///     patched method. op "state": "door open" or "door closed". Returns "no door" when none is near.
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
            result = Use(player, door);
        }
        else
        {
            int state = door.GetComponent<ZNetView>().GetZDO().GetInt(ZDOVars.s_state);
            result = state == 0 ? "door closed" : "door open";
            ModLog.Verbose($"KeyTestHooks.DoorUse(state): {door.name} state={state} returns {result}");
        }

        return result;
    }

    private static string Use(Player player, Door door)
    {
        string result;
        try
        {
            Interact.Invoke(player, new object[] { door.gameObject, false, false });
            result = "interact called";
        }
        catch (TargetInvocationException e)
        {
            result = $"interact threw {e.InnerException?.GetType().FullName}: {e.InnerException?.Message}";
            ModLog.Warn($"KeyTestHooks.Use: {result} (door={door.name})");
        }
        catch (Exception e)
        {
            result = $"interact failed {e.GetType().FullName}: {e.Message}";
            ModLog.Warn($"KeyTestHooks.Use: {result} (door={door.name})");
        }

        ModLog.Verbose($"KeyTestHooks.Use: {door.name} returns {result}");
        return result;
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
