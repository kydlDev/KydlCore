// ItemsFeature.cs - The KY-Items registry (spec 5)

using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Items.Contracts;

namespace KydlCore.Features.Items.Infrastructure;

/// <summary>
///     The KY-Items registry (spec 5). Always on (MIGRATION_DECISIONS B12). Start hooks the registry to the game side
///     (Integrations/Valheim/ValheimItems).
/// </summary>
internal sealed class ItemsFeature : IFeature
{
    internal const string FeatureId = "ky-items";
    private const bool AlwaysOn = true;

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("ItemsFeature.IsEnabled:20", CoreLog.Brief, "ItemsFeature.IsEnabled returns");
        }

        return AlwaysOn;
    }

    public bool Start()
    {
        bool hooked = KyItems.Init();
        ModLog.Verbose($"ItemsFeature: started (game side hooked {hooked})");
        return hooked;
    }

    public bool Stop()
    {
        ModLog.Verbose("ItemsFeature: stopped (the registry keeps its entries until the game exits)");
        return KyItems.All != null;
    }
}
