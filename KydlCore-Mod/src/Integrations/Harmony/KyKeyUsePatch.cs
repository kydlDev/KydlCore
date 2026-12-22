// KyKeyUsePatch.cs - KydlCore 1.3.0: the game's own Use (E) does not also run while a KyKey that includes the use key
// is held

using HarmonyLib;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     KydlCore 1.3.0: a key bound with <see cref="KyKey.BlockingVanillaUse" /> (for example Shift+E) must not also sit
///     the player down, open a chest or switch a door. The game runs its interact in <c>Player.Interact</c> (private,
///     called once per Use press and while Use is held); this prefix skips it for the local player while such a key is
///     held. Every other interact goes on as usual.
/// </summary>
[HarmonyPatch(typeof(Player), "Interact")]
internal static class KyKeyUsePatch
{
    [HarmonyPrefix]
    private static bool Prefix(Player __instance)
    {
        bool run = __instance != Player.m_localPlayer || !KyKey.UseBlocked();
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKeyUsePatch.Prefix", CoreLog.Brief,
                $"KyKeyUsePatch.Prefix: returns run={run} (the game's Use " +
                $"{(run ? "goes on" : "is held back by a key")})");
        }

        return run;
    }
}
