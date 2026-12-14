// ConfigReloader.cs - SHARED

using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED. Reloads the config when the .cfg file is saved on disk. The watcher only sets a flag (it runs on another
///     thread); Tick (from Plugin.Update) reloads on the main thread 0.5 s later, because editors save in several
///     writes. Dispose from Plugin.OnDestroy.
/// </summary>
public sealed class ConfigReloader : IDisposable
{
    private const string LogConfigReloaderConfigReloaderReturnsLine112 = "ConfigReloader.ConfigReloader: returns (line 112)";
    private const string LogConfigReloaderDispose157 = "ConfigReloader.Dispose:157";
    private const string LogConfigReloaderDisposeReturnsLine157 = "ConfigReloader.Dispose: returns (line 157)";
    private const string LogConfigReloaderStopped = "ConfigReloader: stopped";
    private const string LogConfigReloaderTick138 = "ConfigReloader.Tick:138";
    private const string LogConfigReloaderTickReturnsFalseLine = "ConfigReloader.Tick: returns false (line 138)";
    private const string LogConfigReloaderTheFileIsGone = "ConfigReloader: the file is gone, nothing reloaded";
    private const string LogConfigFileChangedOnDisk = "Config file changed on disk - reloaded.";

    private readonly ConfigFile _config;
    private readonly ModContext _ctx;
    private volatile bool _changed;
    private float _reloadAt;
    private int _retries;
    private FileSystemWatcher _watcher;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public ConfigReloader(ConfigFile config)
    {
        _ctx = ModContexts.For(Assembly.GetCallingAssembly());
        _config = config;
        // PROJECT_RULES 17 (hot reload) needs proof in the log: every changed player setting is written with its new
        // value, whether it came from the .cfg file, Configuration Manager or code (RearViewCamera T-G009: FOV / mirror
        // changes left no trace).
        _config.SettingChanged += (s, e) =>
        {
            ConfigEntryBase entry = e != null ? e.ChangedSetting : null;
            if (entry == null)
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogConfigReloaderConfigReloaderReturnsLine112);
                }

                return;
            }

            ModLog.Info(_ctx,
                $"Config: [{entry.Definition.Section}] {entry.Definition.Key} = {entry.BoxedValue} (applied live)");
        };
        try
        {
            string path = config.ConfigFilePath;
            _watcher = new FileSystemWatcher(Path.GetDirectoryName(path), Path.GetFileName(path))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size
            };
            _watcher.Changed += (s, e) => _changed = true;
            _watcher.Created += (s, e) => _changed = true;
            _watcher.Renamed +=
                (s, e) => _changed = true; // some editors save to a temp file and rename it over the config
            _watcher.EnableRaisingEvents = true;
            ModLog.Verbose(_ctx, $"ConfigReloader: watching {path}");
        }
        catch (ArgumentException e)
        {
            ModLog.Warn(_ctx,
                $"Config file watcher not started (bad path; edits to the .cfg need a restart): {e.Message}");
        }
        catch (IOException e)
        {
            ModLog.Warn(_ctx, $"Config file watcher not started (edits to the .cfg need a restart): {e.Message}");
        }
    }

    public bool Watching => _watcher != null && _watcher.EnableRaisingEvents;

    public void Dispose()
    {
        if (_watcher == null)
        {
            if (CoreLog.Due("ConfigReloader.Dispose:157", CoreLog.Brief))
            {
                ModLog.Every(LogConfigReloaderDispose157, CoreLog.Brief, LogConfigReloaderDisposeReturnsLine157);
            }

            return;
        }

        _watcher.EnableRaisingEvents = false;
        _watcher.Dispose();
        _watcher = null;
        ModLog.Verbose(_ctx, LogConfigReloaderStopped);
    }

    /// Every frame. Expected outcome: true when the config was reloaded in this call.
    public bool Tick()
    {
        if (_changed)
        {
            _changed = false;
            _reloadAt = Time.realtimeSinceStartup + 0.5f;
            _retries = 0;
        }

        if (_reloadAt <= 0f || Time.realtimeSinceStartup < _reloadAt)
        {
            if (CoreLog.Due("ConfigReloader.Tick:138", CoreLog.Brief))
            {
                ModLog.Every(LogConfigReloaderTick138, CoreLog.Brief, LogConfigReloaderTickReturnsFalseLine);
            }

            return false;
        }

        _reloadAt = 0f;
        try
        {
            if (!File.Exists(_config.ConfigFilePath))
            {
                ModLog.Verbose(_ctx, LogConfigReloaderTheFileIsGone);
                return false;
            }

            _config.Reload(); // raises SettingChanged for every entry whose value differs
            ModLog.Info(_ctx, LogConfigFileChangedOnDisk);
            return true;
        }
        catch (IOException e)
        {
            if (++_retries <= 3)
            {
                _reloadAt = Time.realtimeSinceStartup + 1f;
                ModLog.Verbose(_ctx, $"ConfigReloader: file locked, retry {_retries}: {e.Message}");
            }
            else
            {
                ModLog.Warn(_ctx, $"Config reload failed: {e.Message}");
            }

            return false;
        }
    }
}
