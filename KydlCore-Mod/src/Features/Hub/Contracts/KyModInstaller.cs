// KyModInstaller.cs - The start and the end of a mod: its page in the F6 menu and its features.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Integrations.Valheim;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>
///     SHARED (KydlCore 1.3.0, D-189: was a copy in 20 mods). The start and the end of a mod: its page in the F6 menu
///     and its features in the <see cref="FeatureRegistry" />. A mod derives from it and names its features
///     (<see cref="CreateFeatures" />); a mod with more than the settings tab overrides <see cref="RegisterPage" /> and
///     <see cref="UnregisterPage" />. Every line is written under the name of the mod.
/// </summary>
public abstract class KyModInstaller
{
    private static readonly Dictionary<Type, KyModInstaller> Installed = new();

    // the installers that are ticked; a new array for every change, so a tick makes no garbage
    private static KyModInstaller[] _running = Array.Empty<KyModInstaller>();

    private readonly ModContext _log;
    private int _mainThread;
    private volatile bool _refreshLater;
    private ConfigReloader _watcher;

    /// <summary>The installer of one mod.</summary>
    /// <param name="modGuid">The BepInEx GUID of the mod.</param>
    /// <param name="title">The name of the mod in the F6 menu.</param>
    /// <param name="config">The config file of the mod (its settings tab).</param>
    protected KyModInstaller(string modGuid, string title, ConfigFile config)
    {
        ModGuid = modGuid;
        Title = title;
        Config = config;
        _log = ModContexts.For(GetType());
        Trace = line => ModLog.Verbose(_log, line);
        Features = new FeatureRegistry(Trace);
        Commands = new CommandDispatcher(Trace);
        ModLog.Verbose(_log, $"KyModInstaller: made for {ModGuid} ('{Title}')");
    }

    /// <summary>The id of the settings tab every mod has.</summary>
    public static string SettingsId { get; } = "settings";

    /// <summary>The features of the mod.</summary>
    public FeatureRegistry Features { get; }

    /// <summary>The commands of the mod.</summary>
    public CommandDispatcher Commands { get; }

    /// <summary>The game's time, for pure code.</summary>
    public IClock Clock { get; } = new GameClock();

    /// <summary>Writes a debug line under the name of the mod.</summary>
    public Action<string> Trace { get; }

    /// <summary>The BepInEx GUID of the mod.</summary>
    protected string ModGuid { get; }

    /// <summary>The name of the mod in the F6 menu.</summary>
    protected string Title { get; }

    /// <summary>The config file of the mod.</summary>
    protected ConfigFile Config { get; }

    /// <summary>The text of the settings tab.</summary>
    protected virtual string SettingsTitle => "Settings";

    /// <summary>The place of the settings tab: a higher number is further right.</summary>
    protected virtual int SettingsOrder => 0;

    /// <summary>
    ///     Every frame (KydlCore's own Update): a config file that was saved outside the game is read again, for every
    ///     mod. Expected outcome: the number of mods looked at.
    /// </summary>
    internal static int TickAll()
    {
        KyModInstaller[] running = _running;
        foreach (KyModInstaller installer in running)
        {
            installer.Tick();
        }

        if (CoreLog.Due("KyModInstaller.TickAll", CoreLog.Slow))
        {
            ModLog.Verbose($"KyModInstaller.TickAll: returns {running.Length}");
        }

        return running.Length;
    }

    /// <summary>
    ///     The installed installer of this type, null before <see cref="Install" /> and after <see cref="Uninstall" />.
    /// </summary>
    public static T Find<T>()
        where T : KyModInstaller
    {
        lock (Installed)
        {
            var current = Installed.TryGetValue(typeof(T), out KyModInstaller found) ? (T)found : null;
            if (CoreLog.Due("KyModInstaller.Find", CoreLog.Slow))
            {
                ModLog.Verbose($"KyModInstaller.Find: {typeof(T).FullName} found={current != null}");
            }

            return current;
        }
    }

    /// <summary>
    ///     Registers the page, adds the features and starts those that are switched on. From now on a changed setting
    ///     switches features at once, also when the config file is saved outside the game: a mod needs no watcher and
    ///     no listener of its own. Expected outcome: true when all of it worked.
    /// </summary>
    public bool Install()
    {
        lock (Installed)
        {
            Installed[GetType()] = this;
            _running = Installed.Values.ToArray();
        }

        bool page = RegisterPage();
        int refused = CreateFeatures().Count(feature => !Add(feature));
        bool started = Refresh();
        bool installed = page && refused == 0 && started;
        Watch();
        ModLog.Verbose(_log,
            $"KyModInstaller.Install: returns {installed} - page={page}, features={Features.Count}, " +
            $"refused={refused}, started={started}");
        return installed;
    }

    /// <summary>
    ///     Starts and stops the features whose switch changed. Expected outcome: true when every switch was applied.
    /// </summary>
    public bool Refresh()
    {
        OperationResponse<int> r = Features.Refresh();
        if (r.Status == ResponseStatus.Failed)
        {
            ModLog.Warn(_log, $"ModInstaller: {r.Reason}");
        }

        ModLog.Verbose(_log, $"KyModInstaller.Refresh: returns {r.IsSuccess} - {r}");
        return r.IsSuccess;
    }

    /// <summary>
    ///     Stops every feature and removes the page. Expected outcome: true when nothing of the mod is left.
    /// </summary>
    public bool Uninstall()
    {
        Unwatch();
        OperationResponse<int> r = Features.StopAll();
        if (!r.IsSuccess)
        {
            ModLog.Warn(_log, $"ModInstaller: {r.Reason}");
        }

        bool gone = UnregisterPage();
        lock (Installed)
        {
            if (Installed.TryGetValue(GetType(), out KyModInstaller current) && ReferenceEquals(current, this))
            {
                Installed.Remove(GetType());
                _running = Installed.Values.ToArray();
            }
        }

        bool uninstalled = r.IsSuccess && gone;
        ModLog.Verbose(_log, $"KyModInstaller.Uninstall: returns {uninstalled} - page gone={gone}");
        return uninstalled;
    }

    /// <summary>The features of the mod, in the order they start.</summary>
    protected abstract IEnumerable<IFeature> CreateFeatures();

    /// <summary>
    ///     The mod's page: its title and its settings tab. A mod with more tabs adds them after calling this. Expected
    ///     outcome: true when the page is there.
    /// </summary>
    protected virtual bool RegisterPage()
    {
        KyHub.SetModTitle(ModGuid, Title);
        bool added = AddSettingsTab();
        ModLog.Verbose(_log, $"KyModInstaller.RegisterPage: returns {added}");
        return added;
    }

    /// <summary>Removes what <see cref="RegisterPage" /> added. Expected outcome: true when it is gone.</summary>
    protected virtual bool UnregisterPage()
    {
        bool gone = RemoveTab(SettingsId);
        ModLog.Verbose(_log, $"KyModInstaller.UnregisterPage: returns {gone}");
        return gone;
    }

    /// <summary>
    ///     Adds the settings tab with these sections of the config file (none named = all). Expected outcome: true when
    ///     the tab is there.
    /// </summary>
    protected bool AddSettingsTab(params string[] sections)
    {
        KyConfigText.RegisterTabs(_log, SettingsTitle);
        KyTab tab = KyHub.AddTab(ModGuid, SettingsId, SettingsTitle, () => KyHub.ConfigEntries(Config, sections),
            SettingsOrder);
        ModLog.Verbose(_log, $"KyModInstaller.AddSettingsTab: added={tab != null}, sections={sections.Length}");
        return tab != null;
    }

    /// <summary>Removes one tab of the mod. Expected outcome: true when it is not there any more.</summary>
    protected bool RemoveTab(string id)
    {
        bool removed = KyHub.RemoveTab(ModGuid, id);
        bool gone = !KyHub.HasTab(ModGuid, id);
        ModLog.Verbose(_log, $"KyModInstaller.RemoveTab: '{id}' was there={removed}, gone={gone}");
        return gone;
    }

    private void Watch()
    {
        _mainThread = Thread.CurrentThread.ManagedThreadId;
        if (Config != null)
        {
            Config.SettingChanged += OnSettingChanged;
            _watcher = new ConfigReloader(Config, _log);
        }

        ModLog.Verbose(_log, $"KyModInstaller.Watch: config watched={_watcher != null}");
    }

    private void Unwatch()
    {
        bool watched = _watcher != null;
        if (watched)
        {
            Config.SettingChanged -= OnSettingChanged;
            _watcher.Dispose();
            _watcher = null;
        }

        ModLog.Verbose(_log, $"KyModInstaller.Unwatch: config was watched={watched}");
    }

    // features may only be started in the game's own thread; a change from another one waits for the next frame
    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        bool now = Thread.CurrentThread.ManagedThreadId == _mainThread;
        if (now)
        {
            Refresh();
        }
        else
        {
            _refreshLater = true;
        }

        ModLog.Verbose(_log, $"KyModInstaller.OnSettingChanged: {e?.ChangedSetting?.Definition.Key}, at once={now}");
    }

    private void Tick()
    {
        _watcher?.Tick();
        bool refresh = _refreshLater;
        if (refresh)
        {
            _refreshLater = false;
            Refresh();
        }

        if (CoreLog.Due("KyModInstaller.Tick", CoreLog.Slow))
        {
            ModLog.Verbose(_log, $"KyModInstaller.Tick: refresh={refresh}");
        }
    }

    private bool Add(IFeature feature)
    {
        OperationResponse<int> r = Features.Add(feature);
        if (!r.IsSuccess)
        {
            ModLog.Error(_log, $"ModInstaller: feature not added - {r.Reason}");
        }

        ModLog.Verbose(_log, $"KyModInstaller.Add: '{feature?.Id}' added={r.IsSuccess}");
        return r.IsSuccess;
    }
}
