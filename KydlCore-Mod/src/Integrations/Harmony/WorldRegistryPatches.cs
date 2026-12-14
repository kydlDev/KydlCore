// WorldRegistryPatches.cs - When the game's prefabs are set up (ZNetScene.Awake, after KyPrefabs put the mods' prefabs
// in), the station co

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     When the game's prefabs are set up (ZNetScene.Awake, after KyPrefabs put the mods' prefabs in), the station
///     conversions, creature drops, creatures and locations of the mods are put in.
/// </summary>
[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class WorldRegistryAfterZNetScene
{
    [HarmonyPriority(Priority.Low)]
    internal static void Postfix()
    {
        int conversions = KyConversions.Apply();
        int drops = KyDrops.Apply();
        ModLog.Verbose($"WorldRegistryAfterZNetScene: {conversions} conversion(s), {drops} drop(s) put in");
    }
}

/// <summary>A trader's list of goods: the items mods sell are added to it.</summary>
[HarmonyPatch(typeof(Trader), nameof(Trader.GetAvailableItems))]
internal static class TradeAddsItems
{
    internal static void Postfix(Trader __instance, ref List<Trader.TradeItem> __result)
    {
        KyTrader trader = KyWorldRules.TraderOf(__instance.gameObject.name);
        List<Trader.TradeItem> extra = KyTrade.ItemsFor(trader);
        __result.AddRange(extra);
        ModLog.Verbose(
            $"TradeAddsItems: trader '{__instance.gameObject.name}' ({trader}) - {extra.Count} item(s) added");
    }
}
