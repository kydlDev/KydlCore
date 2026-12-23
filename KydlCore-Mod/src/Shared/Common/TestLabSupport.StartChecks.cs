// TestLabSupport.StartChecks.cs - Test helper: the start-up checks every mod's InGameTests has.

using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;

namespace KydlCore.Common;

/// <summary>
///     Test helper: the start-up checks every mod's InGameTests has (KydlCore 1.3.0, D-189: was a copy in 20 mods).
///     Each returns "PASS: ...", "FAIL: ..." or "SKIP: ..." with the numbers that decided it, and changes nothing.
/// </summary>
public static partial class TestLabSupport
{
    /// <summary>Is the config bound, and is the mod on? Expected outcome: PASS, SKIP while the mod is off.</summary>
    public static string ConfigBound(ConfigEntry<bool> enableMod, ConfigEntry<bool> debugLog)
    {
        bool bound = enableMod != null && debugLog != null;
        string on = bound && enableMod.Value
            ? $"PASS: Enable Mod on, debug log {debugLog.Value}"
            : "SKIP: Enable Mod is off in the config";
        string verdict = bound ? on : "FAIL: ModSettings.Bind did not run (Enable Mod or the debug log is null)";
        ModLog.Verbose($"TestLabSupport.ConfigBound: returns {verdict}");
        return verdict;
    }

    /// <summary>Were the mod's features added? Expected outcome: PASS with how many of them run.</summary>
    public static string FeaturesInstalled(KyModInstaller installer)
    {
        FeatureRegistry features = installer?.Features;
        string counted = features == null || features.Count == 0
            ? "FAIL: no feature registered"
            : $"PASS: {features.Count} feature(s), {features.All.Count(f => features.IsRunning(f.Id))} running";
        string verdict = installer == null ? "FAIL: ModInstaller.Install did not run" : counted;
        ModLog.Verbose($"TestLabSupport.FeaturesInstalled: returns {verdict}");
        return verdict;
    }

    /// <summary>Is this plugin loaded? Expected outcome: PASS with its version.</summary>
    public static string PluginLoaded(string modGuid)
    {
        bool loaded = Chainloader.PluginInfos.TryGetValue(modGuid, out PluginInfo info);
        string verdict = loaded
            ? $"PASS: {modGuid} {info.Metadata.Version} is loaded"
            : $"FAIL: {modGuid} is not loaded";
        ModLog.Verbose($"TestLabSupport.PluginLoaded: returns {verdict}");
        return verdict;
    }

    /// <summary>Is the player in the world? Expected outcome: PASS with name and place.</summary>
    public static string PlayerPresent()
    {
        Player player = Player.m_localPlayer;
        string verdict = player != null
            ? $"PASS: {player.GetPlayerName()} at {player.transform.position:F1}"
            : "FAIL: no local player 5 s after the world loaded";
        ModLog.Verbose($"TestLabSupport.PlayerPresent: returns {verdict}");
        return verdict;
    }
}
