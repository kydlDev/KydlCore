// KyItemsTab.cs - KydlCore's own tabs in the KY hub (PLAN T-041, DESIGN 6, open question U1): "Settings" (its own config, the sa

using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Features.Items.Contracts;
using KydlCore.Presentation.Hub.Pages;
using KydlCore.Ui;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Registration;

/// <summary>
///     KydlCore's own tabs in the KY hub (PLAN T-041, DESIGN 6, open question U1): "Settings" (its own config, the same
///     page as the automatic one, which a mod loses as soon as it registers any tab) and "KY-Items" (the list of the
///     user's items / pieces found by <see cref="KyItems" />). The KY-Items tab exists only while the registry has
///     entries (user: shown only when one of his mods with items is installed). Game / UI code: tested in game.
/// </summary>
[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible",
    Justification =
        "Set once while the plugin starts (or swapped by tests); the other mods read them, so they cannot be readonly")]
internal static class KyItemsTab
{
    private const int MarginLeft12 = 12;
    private const int MarginTop2 = 2;
    private const int MarginBottom2 = 2;
    private const int Width28 = 28;
    private const int Height28 = 28;
    private const int MarginRight8 = 8;

    internal const string SettingsId = "settings", ItemsId = "ky-items", MaterialsId = "ky-materials";
    private const int ItemsOrder = 10, MaterialsOrder = 11;

    // The page: the user's prefabs grouped by mod, text at the settings page size (D-061).
    /// <summary>
    ///     Test / visual-check aid (rule 42): only the entries of this mod guid are listed ("" = all mods). Set by the
    ///     test hook kc.kyItemsFilter.
    /// </summary>
    internal static string ModFilter = "";

    /// <summary>True when the pages show the grid ([General] KY-Items View).</summary>
    internal static bool Grid => ModSettings.KyItemsView != null && ModSettings.KyItemsView.Value == ItemsView.Grid;

    /// <summary>
    ///     Registers the Settings tab and follows the registry: the KY-Items tab appears and disappears with its
    ///     entries.
    /// </summary>
    /// Expected outcome: true when the Settings tab is registered.
    internal static bool Init()
    {
        KyTab settings = KyHub.AddTab(Plugin.ModGuid, SettingsId, "Settings",
            () => KyHub.ConfigEntries(Plugin.Instance.Config));
        KyItems.Changed -= OnItemsChanged;
        KyItems.Changed += OnItemsChanged;
        Sync();
        ModLog.Verbose(
            $"KyItemsTab: Settings tab {(settings != null ? "registered" : "FAILED")}, following KyItems.Changed");
        return settings != null;
    }

    private static void OnItemsChanged(object sender, EventArgs e)
    {
        CoreLog.Verbose("KyItemsTab.OnItemsChanged: the list of items changed");
        Sync();
    }

    private static void Sync()
    {
        if (CoreLog.Due("KyItemsTab.Sync", CoreLog.Brief))
        {
            ModLog.Every("KyItemsTab.Sync", CoreLog.Brief, "KyItemsTab.Sync()");
        }

        SyncTab(ItemsId, "KY-Items", ItemsOrder, e => e.Kind != KyKind.Material);
        SyncTab(MaterialsId, "Materials", MaterialsOrder, e => e.Kind == KyKind.Material);
    }

    // One tab per kind of list: shown only while it has entries (Materials = ingredients, gatherables and world
    // deposits of the user's mods).
    private static void SyncTab(string id, string title, int order, Func<KyEntry, bool> wanted)
    {
        int count = KyItems.All.Count(wanted);
        if (count > 0)
        {
            KyHub.AddTab(Plugin.ModGuid, id, title, () => Build(wanted, id), order);
        }
        else
        {
            KyHub.RemoveTab(Plugin.ModGuid, id);
        }

        ModLog.Verbose(
            $"KyItemsTab:" +
            $" {(count > 0 ? $"{title} tab shown ({count} prefab(s))" : $"no entries, {title} tab hidden")}");
        if (count > 0)
        {
            HubHost.Refresh(Plugin.ModGuid, id);
        }
    }

    private static VisualElement Build(Func<KyEntry, bool> wanted, string id)
    {
        var page = new VisualElement { name = "kydl-kyitems-page" };
        page.style.flexShrink = 0;
        var shown = KyItems.All.Where(wanted).Where(e => string.IsNullOrEmpty(ModFilter) || e.ModGuid == ModFilter)
            .ToList();
        var groups = shown.GroupBy(e => string.IsNullOrEmpty(e.ModName) ? e.ModGuid : e.ModName).ToList();
        bool grid = Grid;
        page.Add(Header(UiControls.Note(shown.Count + " prefab(s) of " + groups.Count + " source(s). " +
                                        (id == MaterialsId
                                            ? "Ingredients, gatherables and world deposits the KydlDev mods contribute."
                                            : $"Items and pieces the KydlDev mods contribute; pieces in the " +
                                              $"'{KyItems.CategoryName}' build category are included.")),
            grid, id));
        foreach (IGrouping<string, KyEntry> group in groups)
        {
            page.Add(UiControls.Heading(group.Key));
            if (grid)
            {
                page.Add(ItemGridView.Build(group.Select(Card).ToList()));
            }
            else
            {
                foreach (KyEntry entry in group)
                {
                    page.Add(Row(entry));
                }
            }
        }

        ConfigPage.ScaleFonts(page);
        ModLog.Verbose(
            $"KyItemsTab: {id} page built ({(grid ? "grid" : "list")}), {shown.Count} prefab(s) in {groups.Count} " +
            $"group(s)");
        return page;
    }

    /// <summary>
    ///     Builds the KY-Items (or, for <see cref="MaterialsId" />, the Materials) page as the hub would (for test
    ///     hooks).
    /// </summary>
    internal static VisualElement BuildPage(string id)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyItemsTab.BuildPage(id={CoreLog.Shown(id)})");
        }

        return id == MaterialsId
            ? Build(e => e.Kind == KyKind.Material, id)
            : Build(e => e.Kind != KyKind.Material, id);
    }

    /// <summary>
    ///     Switches between the list and the grid (the button at the top right of the page) and rebuilds both pages.
    ///     Expected outcome: the new view (true = grid).
    /// </summary>
    internal static bool ToggleView()
    {
        if (ModSettings.KyItemsView == null)
        {
            if (CoreLog.Due("KyItemsTab.ToggleView:92", CoreLog.Brief))
            {
                ModLog.Every("KyItemsTab.ToggleView:92", CoreLog.Brief, "KyItemsTab.ToggleView: returns false (line 92)");
            }

            return false;
        }

        ModSettings.KyItemsView.Value = Grid ? ItemsView.List : ItemsView.Grid;
        ModLog.Info($"KyItemsTab: view {ModSettings.KyItemsView.Value}");
        HubHost.Refresh(Plugin.ModGuid, ItemsId);
        HubHost.Refresh(Plugin.ModGuid, MaterialsId);
        {
            bool toggleView = Grid;
            if (CoreLog.Due("KyItemsTab.ToggleView:97", CoreLog.Brief))
            {
                ModLog.Every("KyItemsTab.ToggleView:97", CoreLog.Brief,
                    $"KyItemsTab.ToggleView: returns {CoreLog.Shown(toggleView)} (line 97)");
            }

            return toggleView;
        }
    }

    // the note on the left, the view switch on the right (top right of the page, user 2026-11-19)
    private static VisualElement Header(VisualElement note, bool grid, string id)
    {
        if (CoreLog.Due("KyItemsTab.Header", CoreLog.Brief))
        {
            ModLog.Every("KyItemsTab.Header", CoreLog.Brief,
                $"KyItemsTab.Header(note={CoreLog.Shown(note)}, grid={CoreLog.Shown(grid)}, id={CoreLog.Shown(id)})");
        }

        var row = new VisualElement { name = "kydl-kyitems-header" };
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.FlexStart;
        row.style.flexShrink = 0;
        note.style.flexGrow = 1;
        note.style.flexShrink = 1;
        row.Add(note);
        Button toggle = UiControls.Button(grid ? "List view" : "Grid view", () => ToggleView());
        toggle.name = "kydl-kyitems-view";
        toggle.style.flexShrink = 0;
        toggle.style.marginLeft = MarginLeft12;
        row.Add(toggle);
        {
            VisualElement headerResult = row;
            if (CoreLog.Due("KyItemsTab.Header:112", CoreLog.Brief))
            {
                ModLog.Every("KyItemsTab.Header:112", CoreLog.Brief,
                    $"KyItemsTab.Header: returns {CoreLog.Shown(headerResult)} (line 112)");
            }

            return headerResult;
        }
    }

    private static ItemCard Card(KyEntry entry)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyItemsTab.Card(entry={CoreLog.Shown(entry)})");
        }

        {
            var card = new ItemCard { Title = entry.DisplayName, Subtitle = entry.Prefab, Icon = entry.Icon };
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyItemsTab.Card: returns {CoreLog.Shown(card)} (line 118)");
            }

            return card;
        }
    }

    private static VisualElement Row(KyEntry entry)
    {
        if (CoreLog.Due("KyItemsTab.Row", CoreLog.Brief))
        {
            ModLog.Every("KyItemsTab.Row", CoreLog.Brief, $"KyItemsTab.Row(entry={CoreLog.Shown(entry)})");
        }

        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.Center;
        r.style.flexShrink = 0;
        r.style.marginTop = MarginTop2;
        r.style.marginBottom = MarginBottom2;
        var icon = new VisualElement { pickingMode = PickingMode.Ignore };
        icon.style.width = Width28;
        icon.style.height = Height28;
        icon.style.flexShrink = 0;
        icon.style.marginRight = MarginRight8;
        if (entry.Icon != null)
        {
            icon.style.backgroundImage = new StyleBackground(entry.Icon);
        }

        r.Add(icon);
        Label name = UiKit.Label(entry.DisplayName, UiKit.NameSize, UiKit.NameColor);
        name.style.flexGrow = 1;
        name.style.whiteSpace = WhiteSpace.NoWrap;
        r.Add(name);
        r.Add(UiKit.Label($"{entry.Kind}  {(string.IsNullOrEmpty(entry.Id) ? entry.Prefab : entry.Id)}",
            UiKit.SmallSize, UiKit.TextDim));
        {
            VisualElement rowResult = r;
            if (CoreLog.Due("KyItemsTab.Row:134", CoreLog.Brief))
            {
                ModLog.Every("KyItemsTab.Row:134", CoreLog.Brief,
                    $"KyItemsTab.Row: returns {CoreLog.Shown(rowResult)} (line 134)");
            }

            return rowResult;
        }
    }
}
