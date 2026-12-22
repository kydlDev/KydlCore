// PrefabPatches.cs - ZNetScene wakes up when a world loads: every prefab a mod added (KyPrefabs.Add) goes into it
// (D-104)

using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Valheim;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     ZNetScene wakes up when a world loads: every prefab a mod added (KyPrefabs.Add) goes into it (D-104).
/// </summary>
[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class ZNetSceneAwakePrefabs
{
    [HarmonyPriority(Priority.High)]
    private static void Postfix(ZNetScene __instance)
    {
        int put = KyPrefabs.RegisterAll(__instance);
        ModLog.Verbose(
            $"ZNetSceneAwakePrefabs: {put} added prefab(s) registered, scene prefabs={__instance.m_prefabs.Count}");
    }
}

/// <summary>
///     The main menu copied the game's ObjectDB (FejdStartup): vanilla prefabs can be cloned from now on. This is a
///     POSTFIX, last in line: as a prefix the signal came before the menu ObjectDB held any item, so a listener that
///     looked up a vanilla item prefab (GunPowdered's "BoltIron") found nothing (2026-11-28, GameProbe B04 in every
///     session) and a "create once" listener never got a second chance.
/// </summary>
[HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.CopyOtherDB))]
internal static class ObjectDBCopyVanilla
{
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(ObjectDB __instance)
    {
        bool available = KyPrefabs.MarkVanillaAvailable();
        ModLog.Verbose(
            $"ObjectDBCopyVanilla: menu ObjectDB copied " +
            $"(items={(__instance == null ? 0 : __instance.m_items.Count)}, instance is " +
            $"ObjectDB.instance={ObjectDB.instance == __instance}) - vanilla available={available}");
    }
}

/// <summary>A world's ObjectDB woke up: KY-Items contributions (items, recipes, pieces) go in (ValheimItems).</summary>
[HarmonyPatch(typeof(ObjectDB), "Awake")]
internal static class ObjectDBAwakeItems
{
    [HarmonyPriority(Priority.Low)]
    private static void Postfix(ObjectDB __instance)
    {
        int applied = ValheimItems.OnObjectDB(__instance, true);
        KyStatusEffects.PutInto(__instance);
        ModLog.Verbose(
            $"ObjectDBAwakeItems: {applied} contribution(s) in ObjectDB ({__instance.m_items.Count} items, " +
            $"{__instance.m_recipes.Count} recipes)");
    }
}

/// <summary>
///     The menu's ObjectDB copied the game's: contributed ITEMS go in (character preview, item lookups); pieces need
///     the world.
/// </summary>
[HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.CopyOtherDB))]
internal static class ObjectDBCopyItems
{
    [HarmonyPriority(Priority.Low)]
    private static void Postfix(ObjectDB __instance)
    {
        int applied = ValheimItems.OnObjectDB(__instance, false);
        KyStatusEffects.PutInto(__instance);
        ModLog.Verbose(
            $"ObjectDBCopyItems: {applied} item contribution(s) in the menu ObjectDB ({__instance.m_items.Count} " +
            $"items)");
    }
}
