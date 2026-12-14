// RpcPatches.cs - ZNet.Awake makes the world session's ZRoutedRpc: the mods' KyRpc messages are registered in it right
// after (D-

using HarmonyLib;
using KydlCore.Common;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     ZNet.Awake makes the world session's ZRoutedRpc: the mods' KyRpc messages are registered in it right after
///     (D-183).
/// </summary>
[HarmonyPatch(typeof(ZNet), "Awake")]
internal static class ZNetAwakeRpcs
{
    internal static void Postfix()
    {
        int done = KyRpc.RegisterAll();
        ModLog.Verbose(
            $"ZNetAwakeRpcs: {done} mod network message(s) registered for this session (server={KyRpc.IsServer})");
    }
}
