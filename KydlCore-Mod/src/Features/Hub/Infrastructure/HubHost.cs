// HubHost.cs - The GAME side of the KY hub (PLAN T-034): the key, the window, the input lock, the list of loaded KydlDev mods

using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Domain;
using KydlCore.Presentation.Hub.Pages;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     The GAME side of the KY hub (PLAN T-034): the key, the window, the input lock, the list of loaded KydlDev mods.
///     What the window looks like is <see cref="HubView" /> (Unity project, shown by the preview too), what it lists is
///     <see cref="HubModel" /> (pure, tested); mods talk to it only through <see cref="KyHub" />. Escape closes the top
///     window (the lock makes the game ignore Escape while it is open, like TextInput).
/// </summary>
internal static class HubHost
{
    private const string LogHubHostTickTheHubIs = "HubHost.Tick: the hub is closed, the key decides";
    private const string LogHubHostTick43 = "HubHost.Tick:43";
    private const string LogHubHostTickReturnsFalseLine = "HubHost.Tick: returns false (line 43)";
    private const string LogHubHostKeyPressedWhileChat = "HubHost: key pressed while chat / console / game menu is open - not opened";
    private const string LogHubHostAlreadyOpenSelectionChanged = "HubHost: already open, selection changed";
    private const string LogHubHostUIToolkitIsNot = "HubHost: UI Toolkit is not available, the hub cannot open";
    private const string LogHubHostOpenFor194 = "HubHost.OpenFor:194";
    private const string LogHubHostOpenForReturns = "HubHost.OpenFor returns";
    private const string LogHubHostClose91 = "HubHost.Close:91";
    private const string LogHubHostCloseReturnsLine91 = "HubHost.Close: returns (line 91)";
    private const string LogHubHostGroupPageReturnsNullLine = "HubHost.GroupPage: returns null (line 149)";
    private const string LogHubHostGroupPageReturnsNullLine2 = "HubHost.GroupPage: returns null (line 151)";
    private const string LogHubHostDisposeConfig = "HubHost.DisposeConfig";
    private const string LogHubHostDisposeConfig2 = "HubHost.DisposeConfig()";
    private const string LogHubHostDisposeConfig225 = "HubHost.DisposeConfig:225";
    private const string LogHubHostDisposeConfigReturnsLine225 = "HubHost.DisposeConfig: returns (line 225)";

    private const string WindowId = KyWindowId.Hub;

    private const long EnforceTextMs = 200;
    private static HubView _view;

    private static float
        // Time.time of the open (the close line says how long: two closes within 2.5 s are no longer 'identical' for
        // the log's repeat filter)
        _openedAt;

    private static ConfigPage
        _config; // the auto Settings page that is on screen (disposed when another page replaces it)

    // User 2026-11-16: every config category of a mod is its own row-2 tab, for every mod (sections that belong
    // together are one tab, see ConfigGroups). The mods register ONE "Settings" tab (or none: the automatic one) that
    // shows all their config entries; the hub shows that tab as one tab per group. Worked out every time the hub opens:
    // a mod may have made new sections since (a row for a new player).
    private static readonly Dictionary<string, List<ConfigGroups.Group>> Groups = new();

    private static WindowStack Stack => KyWindows.Stack; // the one stack of the hub and the KyUi windows

    internal static bool IsOpen => _view != null;

    /// <summary>D-176: the hub window's element while it is open (the gamepad navigation's scope), else null.</summary>
    internal static VisualElement ViewRoot => _view?.Root;

    /// <summary>
    ///     Every frame (Plugin.Update): the hub key opens / closes the hub, Escape closes the top window. Returns
    ///     whether the hub is open.
    /// </summary>
    internal static bool Tick()
    {
        if (KeyCapture.Blocks)
        {
            bool isOpen = IsOpen;
            if (CoreLog.Due("HubHost.Tick:36", CoreLog.Brief))
            {
                ModLog.Every("HubHost.Tick:39", CoreLog.Brief, $"HubHost.Tick: returns {CoreLog.Shown(isOpen)} (line 39)");
            }

            return isOpen;
        } // a key is being chosen for a setting (maybe this very key): it must not toggle the hub

        KeyCode key = ModSettings.HubKey != null ? ModSettings.HubKey.Value : KeyCode.None;
        if (!IsOpen)
        {
            if (CoreLog.On)
            {
                ModLog.Verbose(LogHubHostTickTheHubIs);
            }

            return OpenOnKey(key);
        }

        if (key != KeyCode.None && ZInput.GetKeyDown(key))
        {
            Close("key"); // Escape: KyWindows.Tick closes the front window
        }

        {
            bool tick = IsOpen;
            if (CoreLog.Due("HubHost.Tick:50", CoreLog.Brief))
            {
                ModLog.Every("HubHost.Tick:53", CoreLog.Brief, $"HubHost.Tick: returns {CoreLog.Shown(tick)} (line 53)");
            }

            return tick;
        }
    }

    private static bool OpenOnKey(KeyCode key)
    {
        if (key == KeyCode.None || !ZInput.GetKeyDown(key))
        {
            if (CoreLog.Due("HubHost.Tick:40", CoreLog.Brief))
            {
                ModLog.Every(LogHubHostTick43, CoreLog.Brief, LogHubHostTickReturnsFalseLine);
            }

            return false;
        }

        if ((Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || Menu.IsVisible())
        {
            ModLog.Verbose(LogHubHostKeyPressedWhileChat);
            return false;
        }

        Open(null, null);
        {
            bool isOpen = IsOpen;
            if (CoreLog.Due("HubHost.Tick:47", CoreLog.Brief))
            {
                ModLog.Every("HubHost.Tick:50", CoreLog.Brief, $"HubHost.Tick: returns {CoreLog.Shown(isOpen)} (line 50)");
            }

            return isOpen;
        }
    }

    /// <summary>
    ///     D-176: the gamepad combo opens / closes the hub like the hub key (not over chat, console or the game menu).
    ///     Returns whether the hub is open.
    /// </summary>
    internal static bool Toggle(string why)
    {
        if (IsOpen)
        {
            Close(why);
            {
                bool isOpen = IsOpen;
                if (CoreLog.On)
                {
                    ModLog.Every("HubHost.Toggle:59", CoreLog.Brief, $"HubHost.Toggle: returns {isOpen} (line 59)");
                }

                return isOpen;
            }
        }

        if ((Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || Menu.IsVisible())
        {
            ModLog.Verbose($"HubHost.Toggle({why}): chat / console / game menu is open - not opened");
            return IsOpen;
        }

        Open(null, null);
        ModLog.Verbose($"HubHost.Toggle({why}): open {IsOpen}");
        return IsOpen;
    }

    /// <summary>
    ///     Opens the hub (or just selects: it is open already) and shows `mod` / `tab`; null = where it was.
    /// </summary>
    internal static void Open(string mod, string tab)
    {
        SyncMods();
        if (mod != null && !KyHub.Model.Select(mod, tab))
        {
            ModLog.Warn($"HubHost: no mod '{mod}' / tab '{tab}' in the hub - showing the last page");
        }

        if (IsOpen)
        {
            Stack.BringToFront(WindowId);
            ModLog.Verbose(LogHubHostAlreadyOpenSelectionChanged);
            return;
        }

        VisualElement root = UiKit.Root;
        if (root == null)
        {
            ModLog.Warn(LogHubHostUIToolkitIsNot);
            return;
        }

        KyWindows.EnsureWired();
        _view = new HubView(KyHub.Model, k => Loc.T(k), Page, () => Close("X"));
        root.Add(_view.Root);
        Stack.Open(WindowId);
        _openedAt = Time.time;
        ModLog.Verbose(
            $"HubHost: opened, {KyHub.Model.ModCount} mod(s), page {KyHub.Model.SelectedMod} " +
            $"/ {KyHub.Model.SelectedTab}");
    }

    private static string OpenFor()
    {
        ModLog.Every(LogHubHostOpenFor194, CoreLog.Brief, LogHubHostOpenForReturns);
        return (Time.time - _openedAt).ToString("F1");
    } // own method: Time.time cannot be compiled outside Unity, so Close() with nothing open stays unit-testable

    internal static void Close(string why)
    {
        if (_view == null)
        {
            if (CoreLog.Due("HubHost.Close:74", CoreLog.Brief))
            {
                ModLog.Every(LogHubHostClose91, CoreLog.Brief, LogHubHostCloseReturnsLine91);
            }

            return;
        }

        _view.Root.RemoveFromHierarchy();
        _view.Dispose();
        _view = null;
        DisposeConfig();
        Stack.Close(WindowId);
        ModLog.Verbose($"HubHost: closed ({why}) after {OpenFor()} s open");
    }

    /// <summary>KyTab.Refresh: build the page again when it is the one on screen.</summary>
    internal static void Refresh(string mod, string tab)
    {
        if (CoreLog.Due("HubHost.Refresh", CoreLog.Brief))
        {
            ModLog.Every("HubHost.Refresh", CoreLog.Brief, $"HubHost.Refresh(mod={CoreLog.Shown(mod)}, tab={CoreLog.Shown(tab)})");
        }

        if (_view != null && KyHub.Model.SelectedMod == mod && KyHub.Model.SelectedTab == tab)
        {
            _view.Refresh();
        }
    }

    // Row 1 = every loaded plugin whose GUID starts "com.kydldev." (BepInEx Chainloader); a SetModTitle name wins over
    // the plugin's own name.
    private static void SyncMods()
    {
        int before = KyHub.Model.ModCount;
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            string guid = info.Metadata.GUID;
            if (!HubModel.IsHubGuid(guid))
            {
                continue;
            }

            KyHub.Model.AddMod(guid, KyHub.TitleOf(guid) ?? info.Metadata.Name);
        }

        ModLog.Verbose($"HubHost: mods listed {before} -> {KyHub.Model.ModCount}");
        SplitSettings();
    }

    private static void SplitSettings()
    {
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            string guid = info.Metadata.GUID;
            if (!HubModel.IsHubGuid(guid) || info.Instance == null || info.Instance.Config == null)
            {
                continue;
            }

            var sections = new List<string>();
            foreach (ConfigDefinition def in info.Instance.Config.Keys)
            {
                if (!sections.Contains(def.Section))
                {
                    sections.Add(def.Section);
                }
            }

            List<ConfigGroups.Group> groups = ConfigGroups.Of(sections);
            Groups[guid] = groups;
            var names = new List<string>();
            foreach (ConfigGroups.Group g in groups)
            {
                names.Add(g.Name);
            }

            KyHub.Model.SplitTab(guid, HubModel.AutoTabId, names);
            ModLog.Verbose(
                $"HubHost: Settings of {guid} shown " +
                $"as" +
                $" {(names.Count < 2 ? "one tab" : $"{names.Count} tabs ({string.Join(", ", names.ToArray())})")}");
        }
    }

    // The page of one part of a mod's Settings tab: the config entries of that group's sections.
    private static VisualElement GroupPage(string mod, string part)
    {
        PluginInfo info;
        List<ConfigGroups.Group> groups;
        if (!Chainloader.PluginInfos.TryGetValue(mod, out info) || info.Instance == null ||
            !Groups.TryGetValue(mod, out groups))
        {
            if (CoreLog.On)
            {
                ModLog.Verbose(LogHubHostGroupPageReturnsNullLine);
            }

            return null;
        }

        ConfigGroups.Group group = groups.Find(g => g.Name == part);
        if (group == null)
        {
            if (CoreLog.On)
            {
                ModLog.Verbose(LogHubHostGroupPageReturnsNullLine2);
            }

            return null;
        }

        AddNewSections(info, group, part);
        try
        {
            // a mod's own panel at the end of the tab (KyHub.SetGroupPanel) draws some sections itself: they are not
            // drawn as plain entries
            KyHub.GroupPanel panel = KyHub.PanelOf(mod, part);
            List<string> plain = ConfigGroups.Shown(group.Sections, panel == null ? null : panel.Replaces);
            // never ConfigPage with no sections: that means "every section of the mod"
            if (plain.Count > 0)
            {
                _config = new ConfigPage(info.Instance.Config, plain.ToArray(), ModContexts.For(info.Instance.GetType().Assembly));
            }

            if (panel == null)
            {
                VisualElement groupPage = _config.Root;
                if (CoreLog.On)
                {
                    ModLog.Verbose($"HubHost.GroupPage: returns {CoreLog.Shown(groupPage)} (line 162)");
                }

                return groupPage;
            }

            VisualElement page = PanelPage(panel);
            {
                VisualElement groupPageResult = page;
                if (CoreLog.On)
                {
                    ModLog.Verbose($"HubHost.GroupPage: returns {CoreLog.Shown(groupPageResult)} (line 170)");
                }

                return groupPageResult;
            }
        }
        catch (Exception e)
        {
            ModLog.Error($"HubHost: the '{part}' settings page of {mod} failed: {e}");
            return null;
        }
    }

    // sections made since the hub was opened (a new player's colour row) still belong to their tab
    private static void AddNewSections(PluginInfo info, ConfigGroups.Group group, string part)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"HubHost.AddNewSections(part={part})");
        }

        foreach (ConfigDefinition def in info.Instance.Config.Keys)
        {
            if (ConfigGroups.NameOf(def.Section) == part && !group.Sections.Contains(def.Section))
            {
                group.Sections.Add(def.Section);
            }
        }
    }

    private static VisualElement PanelPage(KyHub.GroupPanel panel)
    {
        var page = new VisualElement { name = "kydl-group-page" };
        page.style.flexShrink = 0;
        // the panel goes above the entries (KyHub.SetGroupPanel atTop / SetGroupPage) or after them
        VisualElement extra = panel.Build();
        if (panel.AtTop && extra != null)
        {
            page.Add(extra);
        }

        if (_config != null)
        {
            page.Add(_config.Root);
        }

        if (!panel.AtTop && extra != null)
        {
            page.Add(extra);
        }

        if (CoreLog.On)
        {
            ModLog.Verbose($"HubHost.PanelPage: returns {CoreLog.Shown(page)}");
        }

        return page;
    }

    // The page factory of HubView: the mod's own page, or the auto Settings page (all config entries) of a mod without
    // tabs.
    private static VisualElement Page(string mod, string tab)
    {
        DisposeConfig();
        VisualElement page = null;
        string part = HubModel.PartOf(tab);
        if (part != null)
        {
            page = UiLog.Within(mod, () => GroupPage(mod, part));
        }
        else if (KyHub.Model.IsAutoTab(mod))
        {
            page = UiLog.Within(mod, () => AutoPage(mod));
        }
        else
        {
            page = KyHub.BuildPage(mod, tab);
        }

        if (page != null)
        {
            // every page, also one a mod built itself, is shown with KydlCore's text sizes and font; repeated while it
            // is on screen, because a page may add rows later (a colour editor that opens, another bubble kind chosen)
            VisualElement shown = page;
            ConfigPage.EnforceText(shown);
            shown.schedule.Execute(() => ConfigPage.EnforceText(shown)).Every(EnforceTextMs);
        }

        KyHub.RaiseTabShown(mod, tab);
        {
            VisualElement pageResult = page;
            if (CoreLog.On)
            {
                ModLog.Verbose($"HubHost.Page: returns {CoreLog.Shown(pageResult)} (line 197)");
            }

            return pageResult;
        }
    }

    private static VisualElement AutoPage(string mod)
    {
        PluginInfo info;
        if (!Chainloader.PluginInfos.TryGetValue(mod, out info) || info.Instance == null)
        {
            ModLog.Warn($"HubHost: no loaded plugin '{mod}' for its Settings page");
            return null;
        }

        try
        {
            _config = new ConfigPage(info.Instance.Config, null, ModContexts.For(info.Instance.GetType().Assembly));
            {
                VisualElement autoPage = _config.Root;
                if (CoreLog.On)
                {
                    ModLog.Verbose($"HubHost.AutoPage: returns {CoreLog.Shown(autoPage)} (line 213)");
                }

                return autoPage;
            }
        }
        catch (Exception e)
        {
            ModLog.Error($"HubHost: the Settings page of {mod} failed: {e}");
            return null;
        }
    }

    private static void DisposeConfig()
    {
        if (CoreLog.Due("HubHost.DisposeConfig", CoreLog.Brief))
        {
            ModLog.Every(LogHubHostDisposeConfig, CoreLog.Brief, LogHubHostDisposeConfig2);
        }

        if (_config == null)
        {
            if (CoreLog.Due("HubHost.DisposeConfig:208", CoreLog.Brief))
            {
                ModLog.Every(LogHubHostDisposeConfig225, CoreLog.Brief, LogHubHostDisposeConfigReturnsLine225);
            }

            return;
        }

        _config.Dispose();
        _config = null;
    }
}
