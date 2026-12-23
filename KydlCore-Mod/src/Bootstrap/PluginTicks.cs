// PluginTicks.cs - what runs every frame (split from Plugin)

using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Infrastructure;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Infrastructure;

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

        KyModInstaller.TickAll(); // every mod's config file, saved outside the game
        KyKey.TickRemembered(); // keys that keep a press for the game's next control frame
        KeyCapture.Tick(); // first: a key chosen for a setting is not also the hub key or Escape
        KeyConflictHost.Tick(); // a world was entered: tell the player which keys clash
        HubHost.Tick();
        KyWindows.Tick(); // Escape closes the front window: the hub or a KyUi window
        HubPad.Tick(); // D-176: the gamepad combo opens the hub; the gamepad drives the front window
    }
}
