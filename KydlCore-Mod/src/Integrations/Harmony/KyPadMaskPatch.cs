// KyPadMaskPatch.cs - D-177: every named game button read goes through ZInput.TryGetButtonState; a claimed control
// reads as not pres

using HarmonyLib;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     D-177: every named game button read goes through ZInput.TryGetButtonState; a claimed control reads as not
///     pressed (KyPadMask).
/// </summary>
[HarmonyPatch(typeof(ZInput), "TryGetButtonState")]
internal static class KyPadMaskPatch
{
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(ZInput __instance, string name, ref bool __result)
    {
        if (!KyPadMask.Blocks(__instance, name))
        {
            if (CoreLog.IsOn())
            {
                ModLog.Every("KyPadMaskPatch.Prefix:free", CoreLog.Normal,
                    $"KyPadMaskPatch.Prefix: {name} read by the game as usual");
            }

            return true;
        }

        __result = false;
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMaskPatch.Prefix:" + name, CoreLog.Brief,
                $"KyPadMaskPatch.Prefix: {name} claimed by a mod - reads as not pressed");
        }

        return false;
    }
}
