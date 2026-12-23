// GameKeysSavedPatch.cs - The player saved the game's own controls: look for key conflicts again.

using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Hub.Infrastructure;

namespace KydlCore.Integrations.Harmony;

/// <summary>The player saved the game's own controls: look for key conflicts again.</summary>
[HarmonyPatch(typeof(ZInput), nameof(ZInput.Save))]
internal static class GameKeysSavedPatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        KeyConflictHost.KeyChanged();
        ModLog.Verbose("GameKeysSavedPatch.Postfix: the game saved its controls");
    }
}
