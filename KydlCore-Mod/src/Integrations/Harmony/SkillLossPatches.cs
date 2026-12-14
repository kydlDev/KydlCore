// SkillLossPatches.cs - A death takes a share of every skill

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     A death takes a share of every skill. The skills of a mod that has settings for them (KySkills.Configure) take
///     their own percentage instead: they are taken out of the game's loss before it and put back after it.
/// </summary>
[HarmonyPatch(typeof(Skills), nameof(Skills.OnDeath))]
internal static class SkillsOnDeath
{
    internal static void Prefix(Skills __instance, out Dictionary<Skills.SkillType, Skills.Skill> __state)
    {
        __state = KySkills.BeginDeathLoss(__instance);
        ModLog.Verbose($"SkillsOnDeath.Prefix: {__state.Count} mod skill(s) handled");
    }

    internal static void Finalizer(Skills __instance, Dictionary<Skills.SkillType, Skills.Skill> __state)
    {
        int restored = KySkills.EndDeathLoss(__instance, __state);
        ModLog.Verbose($"SkillsOnDeath.Finalizer: {restored} skill(s) restored");
    }
}
