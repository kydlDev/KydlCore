// PluginTicks.cs - what runs every frame (split from Plugin)

using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Infrastructure;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Integrations.Valheim;
using KydlCore.Presentation.Hub;
using KydlCore.Ui;

namespace KydlCore.Bootstrap;

/// <summary>The per-frame work of the plugin, in the order that matters.</summary>
internal static class PluginTicks
{
    internal static void Run(ConfigReloader watcher)
    {
        if (CoreLog.Due("PluginTicks.Run", CoreLog.Brief))
        {
            ModLog.Every("PluginTicks.Run", CoreLog.Brief, "PluginTicks.Run()");
        }

        FlightHost.Tick(); // the flight recorder: one sample per interval, queued dumps written
        if (watcher != null)
        {
            watcher.Tick();
        }

        KeyCapture.Tick(); // first: a key chosen for a setting is not also the hub key or Escape
        HubHost.Tick();
        KyWindows.Tick(); // Escape closes the front window: the hub or a KyUi window
        HubPad.Tick(); // D-176: the gamepad combo opens the hub; the gamepad drives the front window
    }
}
