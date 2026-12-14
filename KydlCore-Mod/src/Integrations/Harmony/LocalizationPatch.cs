// LocalizationPatch.cs - The game loads its language files in Localization.SetupLanguage (and clears its table on a language change): e

using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Integrations.Valheim;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     The game loads its language files in Localization.SetupLanguage (and clears its table on a language change):
///     every mod's English texts are added right after (GameText, D-104).
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(Localization), nameof(Localization.SetupLanguage))]
internal static class LocalizationPatch
{
    private static void Postfix(Localization __instance, string language, bool __result)
    {
        int added = GameText.AddAll(__instance);
        ModLog.Verbose(
            $"LocalizationPatch: SetupLanguage('{language}') loaded={__result} - {added} mod word(s) added after it");
    }
}

/// <summary>
///     A word of a mod's registered English table that the game's table lacks at display time (another mod replaced or
///     cleared the table, a language change, a cached "[key]") shows as "[key]". The text is taken from the mod's own
///     table instead, so an item never shows its bare key.
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(Localization), nameof(Localization.Localize), typeof(string))]
internal static class LocalizeMissingWord
{
    private static void Postfix(string text, ref string __result)
    {
        bool missing = __result != null && __result.IndexOf('[') >= 0 && __result.IndexOf(']') > 0;
        string replaced = missing ? ModContexts.ReplaceMissing(__result) : __result;
        bool known =
            missing && !ReferenceEquals(replaced, __result); // also "[a]: [b]" inside a longer text (KydlCore 1.2.4)
        if (known)
        {
            __result = replaced;
        }

        if (known || CoreLog.Due("LocalizeMissingWord", CoreLog.Slow))
        {
            ModLog.Every("LocalizeMissingWord", CoreLog.Slow,
                $"LocalizeMissingWord: '{text}' missing={missing}, from the mod's own table={known}");
        }
    }
}
