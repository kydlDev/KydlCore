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
    private const string LogItemsFeatureIsEnabled20 = "ItemsFeature.IsEnabled:20";
    private const string LogItemsFeatureIsEnabledReturns = "ItemsFeature.IsEnabled returns";
    private const string LogItemsFeatureStoppedTheRegistryKeeps = "ItemsFeature: stopped (the registry keeps its entries until the game exits)";

    internal const string FeatureId = "ky-items";
    private const bool AlwaysOn = true;

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        ModLog.Every(LogItemsFeatureIsEnabled20, CoreLog.Brief, LogItemsFeatureIsEnabledReturns);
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
        ModLog.Verbose(LogItemsFeatureStoppedTheRegistryKeeps);
        return KyItems.All != null;
    }
}
