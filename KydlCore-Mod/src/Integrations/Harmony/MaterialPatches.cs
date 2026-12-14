// MaterialPatches.cs - When the game's ZoneSystem starts, every material and shader of the game is loaded: KyMaterials
// swaps the plac

using HarmonyLib;
using KydlCore.Common;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     When the game's ZoneSystem starts, every material and shader of the game is loaded: KyMaterials swaps the
///     placeholders of the mods' prefabs then. Very early (priority), so other mods see the real materials.
/// </summary>
[HarmonyPatch(typeof(ZoneSystem), "Start")]
internal static class MaterialsAfterZoneStart
{
    [HarmonyPriority(Priority.VeryHigh)]
    internal static void Postfix()
    {
        int ran = KyMaterials.Apply();
        ModLog.Verbose($"MaterialsAfterZoneStart: {ran} job(s) run");
    }
}
