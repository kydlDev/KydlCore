// HubFeature.cs - The KY hub (F6) and KydlCore's own tabs (Settings, KY-Items)

using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Presentation.Hub.Registration;
using KydlCore.Ui;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     The KY hub (F6) and KydlCore's own tabs (Settings, KY-Items). Always on (MIGRATION_DECISIONS B12). Start
///     registers KydlCore's tabs; Stop (plugin unload only) closes every window. The hub's public API is
///     <see cref="KyHub" /> (namespace KydlCore, used by every mod).
/// </summary>
internal sealed class HubFeature : IFeature
{
    internal const string FeatureId = "hub";
    private const bool AlwaysOn = true;

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("HubFeature.IsEnabled:22", CoreLog.Brief, "HubFeature.IsEnabled returns");
        }

        return AlwaysOn;
    }

    public bool Start()
    {
        HubView.DefaultTitleLabel = HubTabText.Label; // tab names in the player's language
        bool tabs = KyItemsTab.Init();
        ModLog.Verbose($"HubFeature: started (KydlCore tabs {tabs})");
        return tabs;
    }

    public bool Stop()
    {
        HubHost.Close("KydlCore stopping");
        KyWindows.CloseAll("KydlCore stopping");
        bool closed = !KyHub.IsOpen;
        ModLog.Verbose($"HubFeature: stopped (hub closed {closed})");
        return closed;
    }
}
