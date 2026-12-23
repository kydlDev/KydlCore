// ModWatch.cs - Watches the settings of one installed mod and switches its features when one changes.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>
///     Watches the settings of one installed mod (<see cref="KyModInstaller" />): a config file that was saved outside
///     the game is read again, and every changed setting switches the features of the mod.
/// </summary>
internal sealed class ModWatch : IDisposable
{
    private static readonly Dictionary<object, ModWatch> Watches = new();

    // the ones that are ticked; a new array for every change, so a tick makes no garbage
    private static ModWatch[] _running = Array.Empty<ModWatch>();

    private readonly ConfigFile _config;
    private readonly ConfigReloader _file;
    private readonly ModContext _log;
    private readonly int _mainThread = Thread.CurrentThread.ManagedThreadId;
    private readonly Func<bool> _refresh;

    // set by config events, which can come from the thread that watches the file
    private volatile bool _later;

    private ModWatch(ConfigFile config, ModContext log, Func<bool> refresh)
    {
        _config = config;
        _log = log;
        _refresh = refresh;
        _file = new ConfigReloader(config, log);
        _config.SettingChanged += OnSettingChanged;
        ModLog.Verbose(_log, $"ModWatch: made, file watched={_file.Watching}");
    }

    /// <summary>The settings are not watched any more. Expected outcome: no listener is left.</summary>
    public void Dispose()
    {
        _config.SettingChanged -= OnSettingChanged;
        _file.Dispose();
        ModLog.Verbose(_log, "ModWatch.Dispose: config not watched any more");
    }

    /// <summary>
    ///     Watches a config file for its installer; an older watch of the same installer ends. Expected outcome: true,
    ///     false for a mod without a config file.
    /// </summary>
    internal static bool Start(object installer, ConfigFile config, ModContext log, Func<bool> refresh)
    {
        Stop(installer);
        bool started = config != null;
        if (started)
        {
            lock (Watches)
            {
                Watches[installer] = new ModWatch(config, log, refresh);
                _running = Watches.Values.ToArray();
            }
        }

        ModLog.Verbose(log, $"ModWatch.Start: returns {started}");
        return started;
    }

    /// <summary>Ends the watch of an installer. Expected outcome: true when there was one.</summary>
    internal static bool Stop(object installer)
    {
        bool watched;
        lock (Watches)
        {
            watched = Watches.TryGetValue(installer, out ModWatch watch);
            if (watched)
            {
                watch.Dispose();
                Watches.Remove(installer);
                _running = Watches.Values.ToArray();
            }
        }

        ModLog.Verbose($"ModWatch.Stop: returns {watched}");
        return watched;
    }

    /// <summary>Every frame (KydlCore's own Update). Expected outcome: the number of mods looked at.</summary>
    internal static int TickAll()
    {
        ModWatch[] running = _running;
        foreach (ModWatch watch in running)
        {
            watch.Tick();
        }

        if (CoreLog.Due("ModWatch.TickAll", CoreLog.Slow))
        {
            ModLog.Verbose($"ModWatch.TickAll: returns {running.Length}");
        }

        return running.Length;
    }

    // features may only be started in the game's own thread; a change from another one waits for the next frame
    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        bool now = Thread.CurrentThread.ManagedThreadId == _mainThread;
        if (now)
        {
            _refresh();
        }
        else
        {
            _later = true;
        }

        ModLog.Verbose(_log, $"ModWatch.OnSettingChanged: {e?.ChangedSetting?.Definition.Key}, at once={now}");
    }

    private void Tick()
    {
        _file.Tick();
        bool refresh = _later;
        if (refresh)
        {
            _later = false;
            _refresh();
        }

        if (CoreLog.Due("ModWatch.Tick", CoreLog.Slow))
        {
            ModLog.Verbose(_log, $"ModWatch.Tick: refresh={refresh}");
        }
    }
}
