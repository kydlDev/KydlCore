// LocationPatches.cs - Before the game's zone system sets its locations up, the mods' locations and vegetation go into
// its lists

using HarmonyLib;
using KydlCore.Common;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     Before the game's zone system sets its locations up, the mods' locations and vegetation go into its lists.
/// </summary>
[HarmonyPatch(typeof(ZoneSystem), "SetupLocations")]
internal static class LocationsIntoZoneSystem
{
    [HarmonyPriority(Priority.VeryHigh)]
    internal static void Prefix(ZoneSystem __instance)
    {
        int locations = KyLocations.AddToZoneSystem(__instance);
        int vegetation = KyVegetation.AddToZoneSystem(__instance);
        ModLog.Verbose($"LocationsIntoZoneSystem: {locations} location(s), {vegetation} vegetation entr(ies) added");
    }
}

/// <summary>The network scene learns the networked objects inside the mods' locations.</summary>
[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class LocationsIntoZNetScene
{
    [HarmonyPriority(Priority.Low)]
    internal static void Postfix()
    {
        int added = KyLocations.AddNetViews();
        ModLog.Verbose($"LocationsIntoZNetScene: {added} networked object(s) added");
    }
}

/// <summary>The minimap shows the icons of the mods' locations.</summary>
[HarmonyPatch(typeof(Minimap), "Awake")]
internal static class LocationsIntoMinimap
{
    internal static void Postfix(Minimap __instance)
    {
        int added = KyLocations.AddMinimapIcons(__instance);
        ModLog.Verbose($"LocationsIntoMinimap: {added} icon(s) added");
    }
}
