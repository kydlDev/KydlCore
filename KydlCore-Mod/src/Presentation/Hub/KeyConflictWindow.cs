// KeyConflictWindow.cs - KydlCore 1.3.0 (user 2026-12-19): the window that tells the player which KydlDev keys clash
// with another key, and lets the player press a new key for each of them right there.

using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Domain;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Ui;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub;

/// <summary>
///     One window per world entry (opened by <see cref="KeyConflictHost" />): for every shortcut used by two or more
///     settings it lists the settings; the keys of KydlDev mods have a button that waits for the next key press
///     (<see cref="KeyCapture" />) and writes it to the mod's own config entry, which the mod reads live. The list is
///     scanned again after each change, so a solved conflict disappears.
/// </summary>
internal static class KeyConflictWindow
{
    private const string WindowId = "key-conflicts";
    private const int CheckSize = 24;
    private const float NameShare = 55f;
    private const int BarPadY = 8;
    private const int BarPadX = 14;
    private const int RowGap = 4;
    private const int BoxGap = 8;
    private const float DisabledOpacity = 0.4f;
    private static readonly HashSet<string> Checked = new();
    private static KyWindow _window;
    private static Button _dismiss;

    /// <summary>Opens the window (an open one is replaced). Expected outcome: the window, null when no UI.</summary>
    internal static KyWindow Open()
    {
        Checked.Clear();
        (VisualElement root, UiScroll scroll) = UiKit.Window(Loc.T("kydlcore_keyclash_title"),
            Loc.T("kydlcore_keyclash_footer"), () => _window?.Close());
        scroll.Root.style.flexGrow = 1;
        scroll.Root.style.flexShrink = 1;
        root.Insert(root.IndexOf(scroll.Root) + 1, BuildBar());
        Fill(scroll);
        _window = KyUi.Open(Plugin.ModGuid, WindowId, root, () => KeyCapture.Cancel("conflict window closed"));
        ModLog.Verbose($"KeyConflictWindow.Open: returns {(_window != null ? "the window" : "null")}");
        return _window;
    }

    // the bar under the list: "do not remind me" on the left (only active with a checked setting), Close on the right;
    // it stays in view however long the list is
    private static VisualElement BuildBar()
    {
        var bar = new VisualElement { name = "kydl-key-conflict-bar" };
        bar.style.flexDirection = FlexDirection.Row;
        bar.style.justifyContent = Justify.SpaceBetween;
        bar.style.alignItems = Align.Center;
        bar.style.flexShrink = 0;
        bar.style.borderTopWidth = 1;
        bar.style.borderTopColor = UiKit.Border;
        UiKit.Pad(bar, BarPadY, BarPadX);
        _dismiss = UiControls.Button(Loc.T("kydlcore_keyclash_dismiss"), DismissChecked);
        _dismiss.SetEnabled(false);
        _dismiss.style.opacity = DisabledOpacity;
        bar.Add(_dismiss);
        bar.Add(UiControls.Button(Loc.T("kydlcore_keyclash_close"), () => _window?.Close(), true));
        ModLog.Verbose("KeyConflictWindow.BuildBar: do not remind me (left), Close (right)");
        return bar;
    }

    private static void DismissChecked()
    {
        KeyConflictHost.Dismiss(Checked);
        ModLog.Info($"KeyConflictWindow: {Checked.Count} setting(s) will not be brought up again");
        _window?.Close();
    }

    private static void ShowDismissState()
    {
        bool any = Checked.Count > 0;
        _dismiss?.SetEnabled(any);
        if (_dismiss != null)
        {
            _dismiss.style.opacity = any ? 1f : DisabledOpacity;
        }

        ModLog.Verbose($"KeyConflictWindow.ShowDismissState: {Checked.Count} setting(s) checked");
    }

    private static void Fill(UiScroll body)
    {
        body.Content.Clear();
        List<KeyConflict> conflicts = KeyConflictRules.Visible(KeyConflictRules.Find(KeyScan.Collect()),
            KeyConflictHost.ReadDismissed());
        Checked.IntersectWith(conflicts.SelectMany(c => c.Owners).Select(KeyConflictRules.DismissKey));
        ShowDismissState();
        if (conflicts.Count == 0)
        {
            body.Content.Add(UiControls.Note(Loc.T("kydlcore_keyclash_none")));
            ModLog.Verbose("KeyConflictWindow.Fill: no conflict left");
            return;
        }

        body.Content.Add(UiControls.Note(Loc.T("kydlcore_keyclash_intro")));
        foreach (KeyConflict conflict in conflicts)
        {
            body.Content.Add(UiControls.Heading(Loc.T("kydlcore_keyclash_used", conflict.Text)));
            foreach (KeyOwner owner in conflict.Owners)
            {
                body.Content.Add(OwnerRow(owner, body));
            }
        }

        ModLog.Verbose($"KeyConflictWindow.Fill: {conflicts.Count} conflict(s) listed");
    }

    // check box (KydlDev settings only) | "Mod / Key" (55%, wraps at the spaces) | the key (the rest)
    private static VisualElement OwnerRow(KeyOwner owner, UiScroll body)
    {
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.flexShrink = 0;
        row.style.marginTop = RowGap;
        row.style.marginBottom = RowGap;
        row.Add(owner.Ours ? CheckBox(owner) : Spacer());
        Label name = UiKit.Label(KeyConflictRules.Display(owner), UiKit.NameSize, UiKit.NameColor);
        name.style.width = Length.Percent(NameShare);
        name.style.flexShrink = 0;
        name.style.whiteSpace = WhiteSpace.Normal;
        row.Add(name);
        VisualElement key = owner.Ours
            ? RebindButton(owner, body)
            : UiKit.Label(owner.Text, UiKit.NameSize, UiKit.TextDim);
        key.style.flexGrow = 1;
        key.style.flexShrink = 1;
        row.Add(key);
        ModLog.Verbose($"KeyConflictWindow.OwnerRow: returns the row of {owner.Id}");
        return row;
    }

    private static VisualElement Spacer()
    {
        var space = new VisualElement();
        space.style.width = CheckSize + BoxGap;
        space.style.flexShrink = 0;
        ModLog.Verbose("KeyConflictWindow.Spacer: returns a gap for a setting of another mod");
        return space;
    }

    private static VisualElement CheckBox(KeyOwner owner)
    {
        string dismissKey = KeyConflictRules.DismissKey(owner);
        Button box = null;
        box = UiControls.Button(Checked.Contains(dismissKey) ? "X" : string.Empty, () =>
        {
            if (!Checked.Remove(dismissKey))
            {
                Checked.Add(dismissKey);
            }

            box.text = Checked.Contains(dismissKey) ? "X" : string.Empty;
            ShowDismissState();
        });
        box.name = "kydl-key-conflict-check";
        box.style.width = CheckSize;
        box.style.height = CheckSize;
        box.style.flexShrink = 0;
        box.style.marginRight = BoxGap;
        ModLog.Verbose($"KeyConflictWindow.CheckBox: returns the box of {owner.Id}");
        return box;
    }

    private static VisualElement RebindButton(KeyOwner owner, UiScroll body)
    {
        var entry = (ConfigEntryBase)owner.Handle;
        bool shortcut = entry.SettingType == typeof(KeyboardShortcut);
        Button button = null;
        button = UiControls.Button(owner.Text, () =>
        {
            button.text = Loc.T("kydlcore_key_press");
            KeyCapture.Begin(shortcut, (main, mods) =>
            {
                entry.BoxedValue = shortcut ? new KeyboardShortcut(main, mods.ToArray()) : main;
                ModLog.Info(
                    $"KeyConflictWindow: {owner.Id} is now " +
                    $"{(shortcut ? ((KeyboardShortcut)entry.BoxedValue).ToString() : main.ToString())}");
                Fill(body);
            }, () => Fill(body));
        });
        button.name = "kydl-key-conflict";
        ModLog.Verbose($"KeyConflictWindow.RebindButton: returns the button for {owner.Id}");
        return button;
    }
}
