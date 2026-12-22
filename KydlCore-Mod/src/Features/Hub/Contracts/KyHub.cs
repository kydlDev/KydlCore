// KyHub.cs - The KY hub (F6): the one menu of every KydlDev mod (DESIGN 3 / 5, PLAN T-034)

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Presentation.Hub.Pages;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>
///     The KY hub (F6): the one menu of every KydlDev mod (DESIGN 3 / 5, PLAN T-034). Row 1 = every loaded plugin whose
///     GUID starts with "com.kydldev.", row 2 = the tabs that mod registered here; a mod that registers none gets one
///     automatic "Settings" tab with all its config entries (D-023). A mod never has its own menu key: it adds tabs
///     and, for something tied to a world object, calls <see cref="Open" />. Calls may come from any mod's Awake: the
///     tab list exists before the hub window does.
/// </summary>
public static class KyHub
{
    private const int DefaultRefreshSeconds = 2;
    private const int Times1000 = 1000;

    internal static readonly HubModel Model = new();
    private static readonly Dictionary<string, Func<VisualElement>> Builders = new();
    private static readonly Dictionary<string, string> Titles = new();
    private static readonly Dictionary<string, KyTab> Tabs = new();

    private static readonly Dictionary<string, GroupPanel> GroupPanels = new();

    private static readonly Dictionary<string, Func<bool>> GroupVisibility = new();

    /// <summary>True while the hub window is open.</summary>
    // Stryker disable once all : false without the game window; the real value is checked in game
    public static bool IsOpen => HubHost.IsOpen;

    /// <summary>
    ///     Raised when a tab's page is shown (the first time it is opened and every time it is built again): mod GUID,
    ///     tab id.
    /// </summary>
    public static event EventHandler<KyTabShownEventArgs> TabShown;

    /// <summary>Same as the full overload; order take their default values (0).</summary>
    public static KyTab AddTab(string modGuid, string id, string title, Func<VisualElement> build)
    {
        ModLog.Verbose("KyHub.AddTab: overload without order (defaults used)");
        return AddTab(modGuid, id, title, build, 0);
    }

    /// <summary>
    ///     Adds a row-2 tab of a mod, or updates the title / page builder / order when the id is already there. `build`
    ///     makes the page content (called every time the tab is shown). Returns null for a blank GUID or id or a null
    ///     `build` (a warning is logged).
    /// </summary>
    public static KyTab AddTab(string modGuid, string id, string title, Func<VisualElement> build, int order)
    {
        if (string.IsNullOrEmpty(modGuid) || string.IsNullOrEmpty(id) || build == null)
        {
            ModLog.Warn(
                $"KyHub.AddTab: needs a mod GUID, a tab id and a page builder (got '{modGuid}', " +
                $"'{id}', {(build == null ? "no builder" : "a builder")})");
            return null;
        }

        string key = Key(modGuid, id);
        Builders[key] = build;
        Model.AddTab(modGuid, id, title, order);
        KyTab tab;
        if (!Tabs.TryGetValue(key, out tab))
        {
            tab = new KyTab { ModGuid = modGuid, Id = id };
            Tabs[key] = tab;
        }

        tab.Title = Model.TabTitle(modGuid, id);
        tab.Order = order;
        ModLog.Verbose($"KyHub: tab {modGuid} / {id} '{tab.Title}' order {order}");
        return tab;
    }

    /// <summary>Same as the full overload; order, refreshSeconds take their default values (0, 2).</summary>
    public static KyTab AddPage(string modGuid, string id, string title, Func<KyPage> build)
    {
        ModLog.Verbose("KyHub.AddPage: overload without order, refreshSeconds (defaults used)");
        return AddPage(modGuid, id, title, build, 0, DefaultRefreshSeconds);
    }

    /// <summary>Same as the full overload; refreshSeconds take their default values (2).</summary>
    public static KyTab AddPage(string modGuid, string id, string title, Func<KyPage> build, int order)
    {
        ModLog.Verbose("KyHub.AddPage: overload without refreshSeconds (defaults used)");
        return AddPage(modGuid, id, title, build, order, DefaultRefreshSeconds);
    }

    /// <summary>
    ///     T-098: adds a row-2 tab whose page is DESCRIBED, not built: `build` returns a <see cref="KyPage" />
    ///     (sections of rows) and KydlCore draws it with its theme and its text size - the mod sets no font, colour or
    ///     size. `build` is called when the tab is shown and again every `refreshSeconds`; the content is replaced only
    ///     when the page's State changed. Returns null for a blank GUID or id or a null `build`.
    /// </summary>
    public static KyTab AddPage(string modGuid, string id, string title, Func<KyPage> build, int order,
        int refreshSeconds)
    {
        if (build == null)
        {
            ModLog.Warn($"KyHub.AddPage: needs a page builder (mod '{modGuid}', tab '{id}')");
            return null;
        }

        return AddTab(modGuid, id, title, () => KyPageView.Host(build, refreshSeconds * Times1000), order);
    }

    /// <summary>Same as the full overload; replaces take their default values (null).</summary>
    public static bool SetGroupPanel(string modGuid, string group, Func<VisualElement> build)
    {
        ModLog.Verbose("KyHub.SetGroupPanel: overload without replaces (defaults used)");
        return SetGroupPanel(modGuid, group, build, null);
    }

    /// <summary>
    ///     Puts a panel of the mod's own at the END of one settings tab of the F6 hub (the tab is named like the config
    ///     category: "Staff of Protection" for the sections "Staff of Protection - Appearance", "Staff of Protection -
    ///     Yourself", ...). `build` is called every time the tab is shown. `replaces` says which config sections of
    ///     that tab the panel draws itself: their plain entries are left out of the F6 page (the F1 menu and the .cfg
    ///     file still hold them); null = none. A second call for the same tab replaces the first. Returns false for a
    ///     blank GUID or tab name or a null `build` (a warning is logged).
    /// </summary>
    public static bool SetGroupPanel(string modGuid, string group, Func<VisualElement> build,
        Func<string, bool> replaces)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose(
                $"GroupPanel.SetGroupPanel(modGuid={CoreLog.Shown(modGuid)}, group={CoreLog.Shown(group)}, " +
                $"build={CoreLog.Shown(build)}, replaces={CoreLog.Shown(replaces)})");
        }

        {
            bool setGroupPanel = SetGroupPanel(modGuid, group, build, replaces, false);
            if (CoreLog.On)
            {
                ModLog.Verbose($"GroupPanel.SetGroupPanel: returns {CoreLog.Shown(setGroupPanel)} (line 108)");
            }

            return setGroupPanel;
        }
    }

    /// <summary>
    ///     Like <see cref="SetGroupPanel(string, string, Func{VisualElement}, Func{string, bool})" />, with the place
    ///     of the panel: `atTop` true puts it ABOVE the tab's config entries (an action that belongs to the category,
    ///     like "take a screenshot now" over the screenshot settings), false at the end.
    /// </summary>
    public static bool SetGroupPanel(string modGuid, string group, Func<VisualElement> build,
        Func<string, bool> replaces, bool atTop)
    {
        if (string.IsNullOrEmpty(modGuid) || string.IsNullOrEmpty(group) || build == null)
        {
            ModLog.Warn(
                $"KyHub.SetGroupPanel: needs a mod GUID, a tab name and a panel builder (got '{modGuid}', " +
                $"'{group}', {(build == null ? "no builder" : "a builder")})");
            return false;
        }

        GroupPanels[Key(modGuid, group)] = new GroupPanel { Build = build, Replaces = replaces, AtTop = atTop };
        ModLog.Verbose($"KyHub: panel at the {(atTop ? "top" : "end")} of the '{group}' tab of {modGuid}");
        return GroupPanels.ContainsKey(Key(modGuid, group));
    }

    /// <summary>Same as the full overload; atTop, refreshSeconds take their default values (true, 2).</summary>
    public static bool SetGroupPage(string modGuid, string group, Func<KyPage> build)
    {
        ModLog.Verbose("KyHub.SetGroupPage: overload without atTop, refreshSeconds (defaults used)");
        return SetGroupPage(modGuid, group, build, true, DefaultRefreshSeconds);
    }

    /// <summary>Same as the full overload; refreshSeconds take their default values (2).</summary>
    public static bool SetGroupPage(string modGuid, string group, Func<KyPage> build, bool atTop)
    {
        ModLog.Verbose("KyHub.SetGroupPage: overload without refreshSeconds (defaults used)");
        return SetGroupPage(modGuid, group, build, atTop, DefaultRefreshSeconds);
    }

    /// <summary>
    ///     A declarative page (<see cref="KyPage" />, the same as <see cref="AddPage" /> draws) as the panel of one
    ///     settings tab, so a mod's own buttons and notes share the tab with the category's config entries instead of
    ///     getting a second tab of the same name. `atTop` true (default) draws it above the entries. The page is
    ///     rebuilt every `refreshSeconds` while shown, like AddPage. Returns false for a blank GUID or tab name or a
    ///     null `build` (a warning is logged).
    /// </summary>
    public static bool SetGroupPage(string modGuid, string group, Func<KyPage> build, bool atTop, int refreshSeconds)
    {
        if (build == null)
        {
            ModLog.Warn($"KyHub.SetGroupPage: needs a page builder (mod '{modGuid}', tab '{group}')");
            return false;
        }

        return SetGroupPanel(modGuid, group, () => KyPageView.Host(build, refreshSeconds * Times1000), null, atTop);
    }

    /// <summary>
    ///     Opens the hub on one settings tab of a mod (the tab of a config category, for example "Brush"). An unknown
    ///     tab opens the hub on the last page.
    /// </summary>
    public static void OpenGroup(string modGuid, string group)
    {
        ModLog.Verbose($"KyHub.OpenGroup: {modGuid} / {group}");
        Open(modGuid, HubModel.PartId(HubModel.AutoTabId, group));
    }

    /// <summary>
    ///     Says who sees one settings tab (a category of a mod's config): while isible answers false the tab is left
    ///     out of the hub, for example an "Admin" category for admins only. Asked each time the hub opens; null shows
    ///     the tab again. Returns false for a blank GUID or tab name.
    /// </summary>
    public static bool SetGroupVisible(string modGuid, string group, Func<bool> visible)
    {
        bool kept = !string.IsNullOrEmpty(modGuid) && !string.IsNullOrEmpty(group);
        if (kept && visible == null)
        {
            GroupVisibility.Remove(Key(modGuid, group));
        }
        else if (kept)
        {
            GroupVisibility[Key(modGuid, group)] = visible;
        }

        ModLog.Verbose($"KyHub.SetGroupVisible: {modGuid} / {group}, rule {visible != null}, returns {kept}");
        return kept;
    }

    /// <summary>False only while the tab's own rule says so.</summary>
    internal static bool GroupVisible(string modGuid, string group)
    {
        bool visible;
        try
        {
            visible = !GroupVisibility.TryGetValue(Key(modGuid, group), out Func<bool> rule) || rule();
        }
        catch (Exception e)
        {
            // one mod's broken rule must not keep the hub from opening for the others; the tab stays hidden
            visible = false;
            ModLog.Warn(
                $"KyHub.GroupVisible: the rule of {modGuid} / {group} failed ({e.GetType().Name}: {e.Message})");
        }

        ModLog.Verbose($"KyHub.GroupVisible: {modGuid} / {group}, returns {visible}");
        return visible;
    }

    /// <summary>
    ///     Takes a panel of <see cref="SetGroupPanel" /> away again: the tab draws all its entries as before. False
    ///     when there was none.
    /// </summary>
    public static bool RemoveGroupPanel(string modGuid, string group)
    {
        bool removed = !string.IsNullOrEmpty(modGuid) && !string.IsNullOrEmpty(group) &&
                       GroupPanels.Remove(Key(modGuid, group));
        ModLog.Verbose($"KyHub: RemoveGroupPanel {modGuid} / {group}{(removed ? "" : " (was not there)")}");
        return removed;
    }

    /// <summary>The panel of a settings tab, or null.</summary>
    internal static GroupPanel PanelOf(string modGuid, string group)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"GroupPanel.PanelOf(modGuid={CoreLog.Shown(modGuid)}, group={CoreLog.Shown(group)})");
        }

        GroupPanel panel;
        {
            GroupPanel panelOf = GroupPanels.TryGetValue(Key(modGuid, group), out panel) ? panel : null;
            if (CoreLog.On)
            {
                ModLog.Verbose($"GroupPanel.PanelOf: returns {CoreLog.Shown(panelOf)} (line 153)");
            }

            return panelOf;
        }
    }

    /// <summary>
    ///     Removes a tab of a mod. False when it was not there. A mod left with no tab shows the automatic "Settings"
    ///     tab again.
    /// </summary>
    public static bool RemoveTab(string modGuid, string id)
    {
        bool removed = Model.RemoveTab(modGuid, id);
        string key = Key(modGuid, id);
        Builders.Remove(key);
        Tabs.Remove(key);
        ModLog.Verbose($"KyHub: RemoveTab {modGuid} / {id}{(removed ? "" : " (was not there)")}");
        return removed;
    }

    /// <summary>
    ///     True when the mod has a row-2 tab with this id (a mod checks its own Stop removed its tab: no stale UI
    ///     registration).
    /// </summary>
    public static bool HasTab(string modGuid, string id)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"GroupPanel.HasTab(modGuid={CoreLog.Shown(modGuid)}, id={CoreLog.Shown(id)})");
        }

        bool valid = !string.IsNullOrEmpty(modGuid) && !string.IsNullOrEmpty(id);
        {
            bool hasTab = valid && Model.HasTab(modGuid, id);
            if (CoreLog.On)
            {
                ModLog.Verbose($"GroupPanel.HasTab: returns {CoreLog.Shown(hasTab)} (line 172)");
            }

            return hasTab;
        }
    }

    /// <summary>Same as the full overload; icon take their default values (null).</summary>
    public static void SetModTitle(string modGuid, string title)
    {
        ModLog.Verbose("KyHub.SetModTitle: overload without icon (defaults used)");
        SetModTitle(modGuid, title, null);
    }

    /// <summary>
    ///     Sets the row-1 name of a mod (the default is the plugin's name). `icon` is reserved for later and not shown
    ///     yet.
    /// </summary>
    public static void SetModTitle(string modGuid, string title, Sprite icon)
    {
        if (!HubModel.IsHubGuid(modGuid))
        {
            ModLog.Warn($"KyHub.SetModTitle: '{modGuid}' is not a KydlDev mod GUID (com.kydldev.*)");
            return;
        }

        Titles[modGuid] = title;
        if (Model.ModTitle(modGuid) != null)
        {
            Model.AddMod(modGuid, title);
        }

        ModLog.Verbose($"KyHub: title of {modGuid} is '{title}'");
    }

    // Stryker disable all : Open needs the running game (UI root, plugin list); tested in game
    /// <summary>Same as the full overload; modGuid, tabId take their default values (null, null).</summary>
    public static void Open()
    {
        ModLog.Verbose("KyHub.Open: overload without modGuid, tabId (defaults used)");
        Open(null, null);
    }

    /// <summary>Same as the full overload; tabId take their default values (null).</summary>
    public static void Open(string modGuid)
    {
        ModLog.Verbose("KyHub.Open: overload without tabId (defaults used)");
        Open(modGuid, null);
    }

    /// <summary>
    ///     Opens the hub (or brings it to the front) and shows a mod / tab; both null = where it was last. Needs the
    ///     game UI: false when it is not there yet.
    /// </summary>
    public static void Open(string modGuid, string tabId)
    {
        ModLog.Verbose($"KyHub: Open {modGuid ?? "(last)"} / {tabId ?? "(last)"}");
        HubHost.Open(modGuid, tabId);
    }
    // Stryker restore all

    /// <summary>Closes the hub window.</summary>
    // Stryker disable once Block : the body only calls the game-side window (nothing to see while no hub is open)
    public static void Close()
    {
        ModLog.Verbose("KyHub: Close");
        // Stryker disable once all : only does something while the hub window is open (game)
        HubHost.Close("KyHub.Close");
    }

    /// <summary>
    ///     A ready page of config entries for a mod's own tab: one control per entry of `file` (all sections, or only
    ///     the named ones), the same controls and hot reload as the automatic Settings tab. Call it inside the `build`
    ///     of <see cref="AddTab" />. Entries tagged Browsable = false are left out.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static VisualElement ConfigEntries(ConfigFile file, params string[] sections)
    {
        ModLog.Verbose(
            $"KyHub: ConfigEntries " +
            $"for {(file == null ? "(no file)" : file.ConfigFilePath)}," +
            $" {(sections == null || sections.Length == 0 ? "all sections" : string.Join(", ", sections))}");
        if (file == null)
        {
            if (CoreLog.On)
            {
                ModLog.Every("KyHub.ConfigEntries:282", CoreLog.Brief, "KyHub.ConfigEntries returns");
            }

            return null;
        }

        // Stryker disable all : needs a real ConfigFile and the UI; tested in game
        var page = new ConfigPage(file, sections, ModContexts.For(Assembly.GetCallingAssembly()));
        page.Root.RegisterCallback<DetachFromPanelEvent>(e =>
            page.Dispose()); // the page stops listening when it leaves the screen
        {
            VisualElement configEntries = page.Root;
            if (CoreLog.Due("GroupPanel.ConfigEntries:213", CoreLog.Brief))
            {
                ModLog.Every("GroupPanel.ConfigEntries:213", CoreLog.Brief,
                    $"GroupPanel.ConfigEntries: returns {CoreLog.Shown(configEntries)} (line 213)");
            }

            return configEntries;
        }
        // Stryker restore all
    }

    internal static string TitleOf(string modGuid)
    {
        if (CoreLog.Due("GroupPanel.TitleOf", CoreLog.Brief))
        {
            ModLog.Every("GroupPanel.TitleOf", CoreLog.Brief, $"GroupPanel.TitleOf(modGuid={CoreLog.Shown(modGuid)})");
        }

        string t;
        {
            string titleOf = Titles.TryGetValue(modGuid, out t) ? t : null;
            if (CoreLog.Due("GroupPanel.TitleOf:221", CoreLog.Brief))
            {
                ModLog.Every("GroupPanel.TitleOf:221", CoreLog.Brief,
                    $"GroupPanel.TitleOf: returns {CoreLog.Shown(titleOf)} (line 221)");
            }

            return titleOf;
        }
    }

    /// <summary>
    ///     The page of a registered tab, or null when the mod registered no builder for it. A throwing builder is
    ///     logged and gives null.
    /// </summary>
    internal static VisualElement BuildPage(string modGuid, string id)
    {
        Func<VisualElement> build;
        if (!Builders.TryGetValue(Key(modGuid, id), out build))
        {
            if (CoreLog.On)
            {
                ModLog.Verbose("GroupPanel.BuildPage: returns null (line 228)");
            }

            return null;
        }

        try
        {
            return UiLog.Within(modGuid, build);
        } // the kit's log lines of this page belong to the mod (UiLog.Owner, D-071)
        // Stryker disable once all : the only effect of the handler is the error line (the null result is tested)
        catch (Exception e)
        {
            ModLog.Error($"KyHub: the page of {modGuid} / {id} failed: {e}");
            return null;
        }
    }

    internal static void RaiseTabShown(string modGuid, string id)
    {
        EventHandler<KyTabShownEventArgs> handler = TabShown;
        if (handler == null)
        {
            if (CoreLog.On)
            {
                ModLog.Verbose("GroupPanel.RaiseTabShown: returns (line 237)");
            }

            return;
        }

        foreach (Delegate d in handler.GetInvocationList())
        {
            var h = (EventHandler<KyTabShownEventArgs>)d;
            try
            {
                h(null, new KyTabShownEventArgs(modGuid, id));
            }
            catch (Exception e)
            {
                ModLog.Error($"KyHub: a TabShown handler failed: {e}");
            }
        }
    }

    private static string Key(string modGuid, string id)
    {
        if (CoreLog.On)
        {
            ModLog.Every("KyHub.Key:380", CoreLog.Brief, "KyHub.Key returns");
        }

        return $"{modGuid}\n{id}";
    }

    /// <summary>
    ///     A panel a mod put into one settings tab (at its end, or at its top), and which config sections of that tab
    ///     it draws instead of the plain entries.
    /// </summary>
    internal sealed class GroupPanel
    {
        internal bool AtTop;
        internal Func<VisualElement> Build;
        internal Func<string, bool> Replaces;
    }
}
