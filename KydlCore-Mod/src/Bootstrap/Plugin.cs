// Plugin.cs - KydlCore: Shared runtime for all KydlDev mods: one UI root and theme, the KY hub window (F6; the one menu
// of e

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Infrastructure;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Integrations.Harmony;
using KydlCore.Integrations.Valheim;
using KydlCore.Presentation.Hub;
using KydlCore.ServerSync;
using KydlCore.Ui;
using UnityEngine;

[assembly: AssemblyVersion(Plugin.ModVersion + ".0")] // one source: ModVersion (Sonar S3904)

namespace KydlCore.Bootstrap;

/// <summary>
///     KydlCore: Shared runtime for all KydlDev mods: one UI root and theme, the KY hub window (F6; the one menu of
///     every KydlDev mod) and the KY-Items category and registry. Entry point. Order in Awake matters: log first, then
///     the config (player settings), then text, then everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
public sealed class Plugin : BaseUnityPlugin, IDisposable
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    /// <summary>The BepInEx GUID; a mod's [BepInDependency] names it.</summary>
    internal const string ModGuid = "com.kydldev.KydlCore";

    /// <summary>The mod's name (log source, cache folder).</summary>
    internal const string ModName = "KydlCore";

    /// <summary>The version; equal to manifest.json and the newest CHANGELOG heading.</summary>
    internal const string ModVersion = "1.3.0";

    /// <summary>The name of the embedded AssetBundle.</summary>
    internal const string BundleName = "kydlcore";

    /// UiKit.Owner: the name part of the one UI root object ("Kydl_UI_" + owner).
    internal const string UiOwner = "Root";

    private ConfigReloader _cfgWatcher;
    private ModInstaller _installer;

    internal static Plugin Instance { get; set; }

    /// This mod's AssetBundle (null while the mod has none yet: Unity has not built one).
    internal static AssetBundle Bundle { get; set; }

    private void Awake()
    {
        WireLogging(this, Logger);
        ErrorWatch.Install(); // D-176: every error of a KydlDev mod is counted, also Unity-log exceptions from our code
        ModLog.Info(
            $"{ModName} {ModVersion} loaded (dll " +
            $"built" +
            $" {File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd HH:mm:ss")})");

        // The shared UI kit (KydlCore.Ui) lives in this DLL only (D-040): Core sets its log sinks, its panel owner and
        // the input lock ONCE. A mod moved onto Core never sets them itself (the last writer would take over). Debug
        // lines only with the debug switch on.
        UiLogSinks.Install(); // UI lines get the owning mod's name and follow its debug switch (D-071)
        WireUiOwner(); // the one UI panel object is called Kydl_UI_Root

        ModSettings.Bind(Config);
        // Network (D-104, KyNetwork): client-only level - a player with only client-only mods + KydlCore joins a server
        // without KydlCore; when both sides have it the versions must be equal (a server running a gameplay mod always
        // has KydlCore). Admin-only settings are decided by the server.
        ConfigSync sync = KyNetwork.Register(ModGuid, ModName, ModVersion, KyNetworkLevel.ClientOnly);
        int shared = KyNetwork.ShareAdminOnly(sync, Config);
        WireGameText(); // mod texts go into the game's own localization
        _cfgWatcher = new ConfigReloader(Config);
        Loc.Register(UiText
            .En); // Ui. = KydlCore.Ui (no using: its sort position depends on the mod name, dotnet format IMPORTS)

        // 1.3.0 (user 2026-12-15): the section names, setting names, descriptions and drop-down values of KydlCore's
        // own config are in its English.json too, so a player can translate the F6 page
        KyConfigText.Register(Config);

        WireBundle();
        // the features (hub, KY-Items) start through the FeatureRegistry (MIGRATION_DECISIONS A4); KydlCore's are
        // always on (B12)
        _installer = new ModInstaller();
        bool installed = _installer.Install();
        ModLog.Verbose(
            $"Plugin: UI owner '{UiKit.Owner}' (root object Kydl_UI_{UiKit.Owner}), input " +
            $"lock {(UiInputLock.Install(ModGuid) ? "installed" : "NOT installed")} (the character does not move " +
            $"while a Core window is open)");
        var harmony = new Harmony(ModGuid);
        harmony.PatchAll(typeof(Plugin).Assembly);
        int categoryPatches =
            BuildCategoryPatchInfo.Install(harmony); // always on, cooperating with other category mods (D-106, D-181)
        ModLog.Verbose(
            $"Plugin: Awake finished (architecture {Architecture.Tag}, {shared} admin-only setting(s) shared, " +
            $"Harmony patches applied (+{categoryPatches} build-category patches), " +
            $"features {(installed ? "started" : "had failures")}, " +
            $"bundle {(Bundle != null ? "loaded" : "none")})");
    }

    private void Start()
    {
        // every plugin has loaded and bound its keys now: the hub key leaves F6 when another plugin uses it
        ModLog.Verbose("Plugin.Start: every plugin is loaded, the hub key is checked");
        KeyFiles.EnsureAll();
        HubKeyFallback.Apply();
        KeyObserver.Install();
    }

    private void Update()
    {
        if (CoreLog.Due("Plugin.Update", CoreLog.Brief))
        {
            ModLog.Every("Plugin.Update", CoreLog.Brief, "Plugin.Update()");
        }

        PluginTicks.Run(_cfgWatcher);
    }

    private void OnDestroy()
    {
        Dispose();
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        HubHost.Close("plugin destroyed");
        KyWindows.CloseAll("plugin destroyed");
        ErrorWatch.Uninstall();
        ModLog.Verbose("Plugin: destroyed");
    }

    /// <summary>Stops the config watcher (S2931). Expected outcome: the watcher is gone.</summary>
    public void Dispose()
    {
        ModLog.Verbose($"Plugin.Dispose: watcher {(_cfgWatcher != null ? "stopped" : "was not running")}");
        if (_cfgWatcher != null)
        {
            _cfgWatcher.Dispose();
            _cfgWatcher = null;
        }
    }

    // The statics are written from static methods (Sonar S2696: an instance member must not write to a static field);
    // BepInEx creates the one plugin instance, Awake is the one place that wires the shared statics.
    private static void WireLogging(Plugin plugin, ManualLogSource logger)
    {
        Instance = plugin;
        ModLog.Init(logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        CoreLog.Sink = ModLog.Verbose; // the pure code logs through ModLog (rule 8, 2026-11-20)
        CoreLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;
        UiLog.DebugOn =
            // the UI kit's own debug lines follow the same switch; the kit cannot use CoreLog (it is copied alone into
            // Unity)
            CoreLog.DebugOn;
        ModLog.Verbose("Plugin.WireLogging: instance, log sinks and debug switches set");
    }

    private static void WireUiOwner()
    {
        UiKit.Owner = UiOwner;
        ModLog.Verbose($"Plugin.WireUiOwner: UI owner {UiOwner}");
    }

    private static void WireGameText()
    {
        Loc.GameSink = GameText.AddIfLoaded;
        ModLog.Verbose("Plugin.WireGameText: mod texts go into the game's localization");
    }

    private static void WireBundle()
    {
        Bundle = PluginBundle.Load();
        ModLog.Verbose($"Plugin.WireBundle: bundle {(Bundle != null ? "loaded" : "none")}");
    }
}
