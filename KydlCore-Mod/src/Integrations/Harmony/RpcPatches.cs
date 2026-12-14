// RpcPatches.cs - ZNet.Awake makes the world session's ZRoutedRpc: the mods' KyRpc messages are registered in it right after (D-

using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using KydlCore.Common;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     ZNet.Awake makes the world session's ZRoutedRpc: the mods' KyRpc messages are registered in it right after
///     (D-183).
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(ZNet), "Awake")]
internal static class ZNetAwakeRpcs
{
    private static void Postfix()
    {
        int done = KyRpc.RegisterAll();
        ModLog.Verbose(
            $"ZNetAwakeRpcs: {done} mod network message(s) registered for this session (server={KyRpc.IsServer})");
    }
}
