// CommandPatches.cs - The game (re)builds its console command list in Terminal.InitTerminal: the mods' KyCommands are registered aga

using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using KydlCore.Common;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     The game (re)builds its console command list in Terminal.InitTerminal: the mods' KyCommands are registered again
///     after it.
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[HarmonyPatch(typeof(Terminal), "InitTerminal")]
internal static class TerminalInitCommands
{
    private static void Postfix()
    {
        int done = KyCommands.RegisterAll();
        ModLog.Verbose($"TerminalInitCommands: {done} mod command(s) registered after the game's list");
    }
}
