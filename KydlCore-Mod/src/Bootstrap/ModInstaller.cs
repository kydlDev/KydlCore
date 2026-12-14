// ModInstaller.cs - KydlCore's composition root (spec "Bootstrap"): the shared services and the features in the 

using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Infrastructure;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Features.Items.Infrastructure;

namespace KydlCore.Bootstrap;

/// <summary>
///     KydlCore's composition root (spec "Bootstrap"): the shared services and the features in the
///     <see cref="FeatureRegistry" />. KydlCore's features are ALWAYS on (MIGRATION_DECISIONS B12: no EnableAll,
///     nothing it does by default can be switched off), so the registry starts them once.
/// </summary>
internal sealed class ModInstaller
{
    private const string LogModInstallerModInstaller = "ModInstaller.ModInstaller()";

    internal ModInstaller()
    {
        if (CoreLog.On)
        {
            ModLog.Verbose(LogModInstallerModInstaller);
        }

        Deps = new DependencyRegistry();
        Features = new FeatureRegistry(Deps.Trace);
    }

    internal static ModInstaller Current { get; private set; }
    internal DependencyRegistry Deps { get; }
    internal FeatureRegistry Features { get; }

    /// Expected outcome: true when every feature started.
    internal bool Install()
    {
        Current = this;
        Add(new DiagnosticsFeature()); // first: the flight recorder hears everything that follows
        Add(new ItemsFeature()); // the hub's KY-Items tab follows the registry
        Add(new HubFeature());
        OperationResponse<int> r = Features.Refresh();
        if (!r.IsSuccess)
        {
            ModLog.Error($"ModInstaller: {r.Reason}");
        }

        ModLog.Verbose($"ModInstaller: {Features.Count} feature(s) - {r}");
        return r.IsSuccess;
    }

    /// Plugin unload. Expected outcome: true when every feature stopped.
    internal bool Uninstall()
    {
        OperationResponse<int> r = Features.StopAll();
        if (!r.IsSuccess)
        {
            ModLog.Warn($"ModInstaller: {r.Reason}");
        }

        if (Current == this)
        {
            Current = null;
        }

        {
            bool isSuccess = r.IsSuccess;
            if (CoreLog.On)
            {
                ModLog.Verbose($"ModInstaller.Uninstall: returns {CoreLog.Shown(isSuccess)} (line 45)");
            }

            return isSuccess;
        }
    }

    private void Add(IFeature feature)
    {
        OperationResponse<int> r = Features.Add(feature);
        if (!r.IsSuccess)
        {
            ModLog.Error($"ModInstaller: feature not added - {r.Reason}");
        }
    }
}
