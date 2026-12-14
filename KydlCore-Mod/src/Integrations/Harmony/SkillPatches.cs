// SkillPatches.cs - The game checks a skill number with Enum.IsDefined: a mod skill (KySkills) is valid too, so saved levels load 

using System;
using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     The game checks a skill number with Enum.IsDefined: a mod skill (KySkills) is valid too, so saved levels load
///     and Raise works.
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(Skills), "IsSkillValid")]
internal static class SkillsIsValid
{
    private static void Postfix(Skills.SkillType type, ref bool __result)
    {
        if (!__result && KySkills.IsCustom(type))
        {
            __result = true;
        }

        if (CoreLog.Due("SkillsIsValid", CoreLog.Normal))
        {
            ModLog.Every("SkillsIsValid", CoreLog.Normal, $"SkillsIsValid: {(int)type} -> {__result}");
        }
    }
}

/// <summary>
///     The game finds a skill's definition in its own list: a mod skill's definition comes from KySkills.
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(Skills), "GetSkillDef")]
internal static class SkillsGetDef
{
    private static void Postfix(Skills.SkillType type, ref Skills.SkillDef __result)
    {
        if (__result == null)
        {
            __result = KySkills.Def(type);
        }

        if (CoreLog.Due("SkillsGetDef", CoreLog.Normal))
        {
            ModLog.Every("SkillsGetDef", CoreLog.Normal, $"SkillsGetDef: {(int)type} -> {(__result == null ? "<none>" : "found")}");
        }
    }
}

/// <summary>
///     The game looks a skill's name up as "$skill_" + number; a negative number breaks the lookup (see
///     KySkillRules.SafeSkillText), so the level-up message and the skills screen showed "[skill_]-123". The text is
///     respelled before the lookup.
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(Localization), nameof(Localization.Localize), typeof(string))]
internal static class LocalizeSkillNumbers
{
    private static void Prefix(ref string text)
    {
        if (text == null || text.IndexOf("$skill_-", StringComparison.Ordinal) < 0)
        {
            if (CoreLog.Due("LocalizeSkillNumbers", CoreLog.Slow))
            {
                ModLog.Every("LocalizeSkillNumbers", CoreLog.Slow,
                    $"LocalizeSkillNumbers: unchanged (text null: {text == null})");
            }

            return;
        }

        string before = text;
        text = KySkillRules.SafeSkillText(text);
        ModLog.Verbose($"LocalizeSkillNumbers: '{before}' -> '{text}'");
    }
}
