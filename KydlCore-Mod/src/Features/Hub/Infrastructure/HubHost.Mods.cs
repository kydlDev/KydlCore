// HubHost.Mods.cs - The mods the hub lists and the settings tabs of each (split from HubHost)

using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Ui;

namespace KydlCore.Features.Hub.Infrastructure;

internal static partial class HubHost
{
    // Row 1 = every loaded plugin whose GUID starts "com.kydldev." (BepInEx Chainloader); a SetModTitle name wins over
    // the plugin's own name.
    private static void SyncMods()
    {
        int before = KyHub.Model.ModCount;
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            string guid = info.Metadata.GUID;
            if (!HubModel.IsHubGuid(guid))
            {
                continue;
            }

            KyHub.Model.AddMod(guid, KyHub.TitleOf(guid) ?? info.Metadata.Name);
        }

        ModLog.Verbose($"HubHost: mods listed {before} -> {KyHub.Model.ModCount}");
        SplitSettings();
    }

    private static void SplitSettings()
    {
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            if (HubModel.IsHubGuid(info.Metadata.GUID) && info.Instance != null && info.Instance.Config != null)
            {
                SplitSettingsOf(info.Metadata.GUID, info.Instance.Config);
            }
        }

        ModLog.Verbose($"HubHost.SplitSettings: {Groups.Count} mod(s) with settings");
    }

    private static void SplitSettingsOf(string guid, ConfigFile config)
    {
        var sections = new List<string>();
        foreach (ConfigDefinition def in config.Keys)
        {
            if (!sections.Contains(def.Section))
            {
                sections.Add(def.Section);
            }
        }

        List<ConfigGroups.Group> groups = ConfigGroups.Of(sections);
        Groups[guid] = groups;
        List<string> names = groups.FindAll(g => KyHub.GroupVisible(guid, g.Name)).ConvertAll(g => g.Name);
        KyHub.Model.SplitTab(guid, HubModel.AutoTabId, names);
        string shown = names.Count < 2 ? "one tab" : $"{names.Count} tabs ({string.Join(", ", names.ToArray())})";
        ModLog.Verbose($"HubHost: Settings of {guid} shown as {shown}");
    }
}
