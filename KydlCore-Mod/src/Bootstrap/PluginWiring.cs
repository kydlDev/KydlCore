// PluginWiring.cs - Connects the shared UI kit and the mods' texts with the game (split from Plugin)

using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Integrations.Valheim;
using KydlCore.ServerSync;
using KydlCore.Ui;

namespace KydlCore.Bootstrap;

/// <summary>The one-time connections of Plugin.Awake that belong to the UI kit, the texts and the network.</summary>
internal static class PluginWiring
{
    /// <summary>The one UI root object is called Kydl_UI_ + this name.</summary>
    internal static void UiOwner(string owner)
    {
        UiKit.Owner = owner;
        ModLog.Verbose($"PluginWiring.UiOwner: UI owner {owner}");
    }

    /// <summary>The texts of the mods go into the game's own localization.</summary>
    internal static void GameTexts()
    {
        Loc.GameSink = GameText.AddIfLoaded;
        ModLog.Verbose("PluginWiring.GameTexts: mod texts go into the game's localization");
    }

    /// <summary>
    ///     The network check (client-only level) and the settings the server decides. Expected outcome: how many
    ///     settings are shared.
    /// </summary>
    internal static int Network(ConfigFile config)
    {
        ConfigSync sync = KyNetwork.Register(Plugin.ModGuid, Plugin.ModName, Plugin.ModVersion,
            KyNetworkLevel.ClientOnly);
        int shared = KyNetwork.ShareAdminOnly(sync, config);
        ModLog.Verbose($"PluginWiring.Network: returns {shared} shared setting(s)");
        return shared;
    }
}
