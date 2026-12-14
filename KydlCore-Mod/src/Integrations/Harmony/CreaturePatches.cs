// CreaturePatches.cs - The game's spawn system starts: the spawn rules of the mods' creatures go into its list

using HarmonyLib;
using KydlCore.Common;

namespace KydlCore.Integrations.Harmony;

/// <summary>The game's spawn system starts: the spawn rules of the mods' creatures go into its list.</summary>
[HarmonyPatch(typeof(SpawnSystem), "Awake")]
internal static class CreaturesIntoSpawnSystem
{
    [HarmonyPriority(Priority.VeryHigh)]
    internal static void Prefix(SpawnSystem __instance)
    {
        int put = KyCreatures.AddToSpawnSystem(__instance);
        ModLog.Verbose($"CreaturesIntoSpawnSystem: {put} spawn rule(s) put in");
    }
}

/// <summary>The game's items are set up: taming and food of the mods' creatures go onto their prefabs.</summary>
[HarmonyPatch(typeof(ObjectDB), "Awake")]
internal static class CreaturesAfterObjectDb
{
    [HarmonyPriority(Priority.Low)]
    internal static void Postfix()
    {
        int updated = KyCreatures.UpdateAi();
        ModLog.Verbose($"CreaturesAfterObjectDb: {updated} creature(s) updated");
    }
}
