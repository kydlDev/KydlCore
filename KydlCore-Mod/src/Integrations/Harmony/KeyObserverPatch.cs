// KeyObserverPatch.cs - KydlCore 1.3.0 (user 2026-12-19): the one Harmony patch of the key observer, applied only when
// the dev switch is on.

using HarmonyLib;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Infrastructure;
using UnityEngine;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     A postfix on <c>Input.GetKeyDown(KeyCode)</c> and <c>ZInput.GetKeyDown(KeyCode, bool)</c>. It does nothing for a
///     key that is not down (the result is false), which is nearly every call, so the cost stays small; see
///     <see cref="KeyObserver" />.
/// </summary>
internal static class KeyObserverPatch
{
    /// <summary>
    ///     Patches both ways a mod can ask for a key: Unity's and the game's. Expected outcome: the patch is live.
    /// </summary>
    internal static void Apply()
    {
        var harmony = new HarmonyLib.Harmony(Plugin.ModGuid + ".observe");
        harmony.Patch(AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), new[] { typeof(KeyCode) }),
            postfix: new HarmonyMethod(typeof(KeyObserverPatch), nameof(Postfix)));
        harmony.Patch(AccessTools.Method(typeof(ZInput), nameof(ZInput.GetKeyDown),
                new[] { typeof(KeyCode), typeof(bool) }),
            postfix: new HarmonyMethod(typeof(KeyObserverPatch), nameof(Postfix)));
        ModLog.Verbose("KeyObserverPatch.Apply: Input.GetKeyDown and ZInput.GetKeyDown are watched");
    }

    private static void Postfix(KeyCode key, bool __result)
    {
        if (__result)
        {
            KeyObserver.OnKeyDown(key);
        }
        else if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyObserverPatch.Postfix", CoreLog.Brief, $"KeyObserverPatch.Postfix({key}): key not down");
        }
        else
        {
            // the key is up and debug logging is off: nothing to do (this runs for every key a mod asks about)
        }
    }
}
