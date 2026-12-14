// KeyHintPatches.cs - KyKeyHints panels: the row template is taken when the game's KeyHints start, the panel replaces the game's hin

using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Integrations.Valheim;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     KyKeyHints panels: the row template is taken when the game's KeyHints start, the panel replaces the game's hints
///     while its item is held.
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(KeyHints), "Start")]
internal static class KeyHintsStart
{
    private static void Postfix(KeyHints __instance)
    {
        bool ready = KeyHintPanels.Start(__instance);
        ModLog.Verbose($"KeyHintsStart: KyKeyHints template ready={ready}");
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(KeyHints), "UpdateHints")]
internal static class KeyHintsUpdate
{
    private static bool Prefix(KeyHints __instance)
    {
        bool runGame = KeyHintPanels.Update(__instance);
        if (CoreLog.Due("KeyHintsUpdate", CoreLog.Normal))
        {
            ModLog.Every("KeyHintsUpdate", CoreLog.Normal, $"KeyHintsUpdate: game hints run={runGame}");
        }

        return runGame;
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(ZInput), nameof(ZInput.Save))]
internal static class ZInputSaveKeyHints
{
    private static void Postfix()
    {
        int marked = KyKeyHints.MarkAllDirty();
        ModLog.Verbose($"ZInputSaveKeyHints: key bindings saved - {marked} KyKeyHints panel(s) redrawn");
    }
}
