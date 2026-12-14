// SkillPatches.cs - The game checks a skill number with Enum.IsDefined: a mod skill (KySkills) is valid too, so saved
// levels load

using System;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     The game checks a skill number with Enum.IsDefined: a mod skill (KySkills) is valid too, so saved levels load
///     and Raise works.
/// </summary>
[HarmonyPatch(typeof(Skills), "IsSkillValid")]
internal static class SkillsIsValid
{
    internal static void Postfix(Skills.SkillType type, ref bool __result)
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
[HarmonyPatch(typeof(Skills), "GetSkillDef")]
internal static class SkillsGetDef
{
    internal static void Postfix(Skills.SkillType type, ref Skills.SkillDef __result)
    {
        if (__result == null)
        {
            __result = KySkills.Def(type);
        }

        if (CoreLog.Due("SkillsGetDef", CoreLog.Normal))
        {
            ModLog.Every("SkillsGetDef", CoreLog.Normal,
                $"SkillsGetDef: {(int)type} -> {(__result == null ? "<none>" : "found")}");
        }
    }
}

/// <summary>
///     The game looks a skill's name up as "$skill_" + number; a negative number breaks the lookup (see
///     KySkillRules.SafeSkillText), so the level-up message and the skills screen showed "[skill_]-123". The text is
///     respelled before the lookup.
/// </summary>
[HarmonyPatch(typeof(Localization), nameof(Localization.Localize), typeof(string))]
internal static class LocalizeSkillNumbers
{
    internal static void Prefix(ref string text)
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
