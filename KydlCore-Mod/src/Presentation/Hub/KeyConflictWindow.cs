// KeyConflictWindow.cs - KydlCore 1.3.0 (user 2026-12-19): the window that tells the player which KydlDev keys clash
// with another key, and lets the player press a new key for each of them right there.

using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Domain;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Ui;
using UnityEngine;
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
    private static KyWindow _window;

    /// <summary>Opens the window (an open one is replaced). Expected outcome: the window, null when no UI.</summary>
    internal static KyWindow Open()
    {
        UiScroll body = null;
        (VisualElement root, UiScroll scroll) = UiKit.Window(Loc.T("kydlcore_keyclash_title"),
            Loc.T("kydlcore_keyclash_footer"), () => _window?.Close());
        body = scroll;
        Fill(body);
        _window = KyUi.Open(Plugin.ModGuid, WindowId, root, () => KeyCapture.Cancel("conflict window closed"));
        ModLog.Verbose($"KeyConflictWindow.Open: returns {(_window != null ? "the window" : "null")}");
        return _window;
    }

    private static void Fill(UiScroll body)
    {
        body.Content.Clear();
        List<KeyConflict> conflicts = KeyConflictRules.Find(KeyScan.Collect());
        if (conflicts.Count == 0)
        {
            body.Content.Add(UiControls.Note(Loc.T("kydlcore_keyclash_none")));
            body.Content.Add(UiControls.Button(Loc.T("kydlcore_keyclash_close"), () => _window?.Close(), true));
            ModLog.Verbose("KeyConflictWindow.Fill: no conflict left");
            return;
        }

        body.Content.Add(UiControls.Note(Loc.T("kydlcore_keyclash_intro")));
        foreach (KeyConflict conflict in conflicts)
        {
            body.Content.Add(UiControls.Heading(Loc.T("kydlcore_keyclash_used", conflict.Text)));
            foreach (KeyOwner owner in conflict.Owners)
            {
                body.Content.Add(owner.Ours
                    ? UiControls.Row(owner.Id, RebindButton(owner, body))
                    : UiControls.Row(owner.Id, UiControls.Note(Loc.T("kydlcore_keyclash_other"))));
            }
        }

        string signature = KeyConflictRules.Signature(conflicts);
        body.Content.Add(UiControls.Line(
            UiControls.Button(Loc.T("kydlcore_keyclash_dismiss"), () =>
            {
                KeyConflictHost.Dismiss(signature);
                _window?.Close();
            }),
            UiControls.Button(Loc.T("kydlcore_keyclash_close"), () => _window?.Close(), true)));
        ModLog.Verbose($"KeyConflictWindow.Fill: {conflicts.Count} conflict(s) listed");
    }

    private static VisualElement RebindButton(KeyOwner owner, UiScroll body)
    {
        var entry = (ConfigEntryBase)owner.Handle;
        bool shortcut = entry.SettingType == typeof(KeyboardShortcut);
        Button button = null;
        button = UiControls.Button(Loc.T("kydlcore_keyclash_change", owner.Text), () =>
        {
            button.text = Loc.T("kydlcore_key_press");
            KeyCapture.Begin(shortcut, (main, mods) =>
            {
                entry.BoxedValue = shortcut ? new KeyboardShortcut(main, mods.ToArray()) : main;
                ModLog.Info($"KeyConflictWindow: {owner.Id} is now {(shortcut ? ((KeyboardShortcut)entry.BoxedValue).ToString() : main.ToString())}");
                Fill(body);
            }, () => Fill(body));
        });
        button.name = "kydl-key-conflict";
        ModLog.Verbose($"KeyConflictWindow.RebindButton: returns the button for {owner.Id}");
        return button;
    }
}
