// KeyHintPanels.cs - Draws the KyKeyHints panels (D-104, D-176): the game's build-hints panel is cloned and emptied, then filled wi

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace KydlCore.Integrations.Valheim;

/// <summary>
///     Draws the KyKeyHints panels (D-104, D-176): the game's build-hints panel is cloned and emptied, then filled with
///     one keyboard row per hint (a copy of the build hints' "Place" row) and one gamepad row per hint (a copy of a
///     build-hints gamepad text row, in the game's own gamepad-hint format). The game's UIInputHint on the clone shows
///     the keyboard or the gamepad side. Game code: tested in game (GunPowdered keyHintTexts / keyHintPad hooks).
/// </summary>
internal static class KeyHintPanels
{
    private const string NoPadRowText = "NOT found (build hints have no gamepad text row)";
    private static readonly Dictionary<string, GameObject> Panels = new();
    private static GameObject _baseKey, _basePad;
    private static KeyHints _owner;
    private static bool _layoutHooked;

    private static readonly AccessTools.FieldRef<KeyHints, bool> HintsEnabled =
        AccessTools.FieldRefAccess<KeyHints, bool>("m_keyHintsEnabled");

    // the kept copy of a game row: made once from the source, never replaced
    private static GameObject EnsureTemplate(GameObject current, GameObject source, string name)
    {
        if (current != null || source == null)
        {
            ModLog.Every("KeyHintPanels.EnsureTemplate", CoreLog.Brief,
                $"KeyHintPanels.EnsureTemplate({name}): returns the kept copy ({current != null})");
            return current;
        }

        GameObject clone = Object.Instantiate(source, KyPrefabs.Holder, false);
        clone.name = name;
        ModLog.Verbose($"KeyHintPanels.EnsureTemplate: made {name}, returns {CoreLog.Shown(clone)}");
        return clone;
    }

    /// <summary>
    ///     KeyHints.Start: the row templates are taken from the build hints. Expected outcome: true when the keyboard
    ///     template exists.
    /// </summary>
    internal static bool Start(KeyHints hints)
    {
        _owner = hints;
        Panels.Clear();
        UIInputHint input = hints.m_buildHints.GetComponent<UIInputHint>();
        Transform keys = input?.m_mouseKeyboardHint?.transform;
        GameObject place = keys == null ? null : keys.Find("Place")?.gameObject;
        _baseKey = EnsureTemplate(_baseKey, place, "KydlCore_KeyHintRow");
        GameObject padRow = PadTemplate(hints, input?.m_gamepadHint?.transform);
        _basePad = EnsureTemplate(_basePad, padRow, "KydlCore_KeyHintPadRow");

        if (!_layoutHooked)
        {
            ZInput.OnInputLayoutChanged += OnLayoutChanged; // the gamepad glyphs follow the controller layout (D-176)
            _layoutHooked = true;
        }

        ModLog.Verbose(
            $"KeyHintPanels.Start: keyboard row " +
            $"template {(_baseKey != null ? "ready" : "NOT found (build hints have no 'Place' row)")}, "
            + $"gamepad row " +
            $"template" +
            $" {(_basePad != null ? $"ready ('{padRow?.name}')" : NoPadRowText)}");
        {
            bool start = _baseKey != null;
            if (CoreLog.On)
            {
                ModLog.Every("KeyHintPanels.Start:51", CoreLog.Brief, $"KeyHintPanels.Start: returns {start} (line 51)");
            }

            return start;
        }
    }

    private static void OnLayoutChanged()
    {
        int marked = KyKeyHints.MarkAllDirty();
        ModLog.Verbose(
            $"KeyHintPanels: controller layout changed to {ZInput.InputLayout} - {marked} panel(s) redrawn on next " +
            $"show");
    }

    private static Transform PadText(KeyHints hints, Transform pad)
    {
        Transform text = hints.m_buildMenuKey != null && hints.m_buildMenuKey.transform.IsChildOf(pad)
            ? hints.m_buildMenuKey.transform
            : null;
        if (text == null)
        {
            TMP_Text first = pad.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
            text = first != null ? first.transform : null;
        }

        ModLog.Verbose($"KeyHintPanels.PadText: returns {CoreLog.Shown(text)}");
        return text;
    }

    // The gamepad row of the build hints that holds the game's own gamepad text (the build-menu row, else the first row
    // with a TextMeshPro text).
    private static GameObject PadTemplate(KeyHints hints, Transform pad)
    {
        if (pad == null)
        {
            ModLog.Verbose("KeyHintPanels.PadTemplate: the build hints have no gamepad side - returns null");
            return null;
        }

        Transform text = PadText(hints, pad);

        Transform row = text;
        while (row != null && row.parent != pad)
        {
            row = row.parent;
        }

        ModLog.Verbose(
            $"KeyHintPanels.PadTemplate: text '{(text != null ? text.name : "<none>")}' in row " +
            $"'{(row != null ? row.name : "<none>")}' ({pad.childCount} gamepad row(s))");
        return row != null ? row.gameObject : null;
    }

    private static GameObject BuiltPanel(KeyHints hints, string item, KyKeyHints.Panel panel)
    {
        if (!Panels.TryGetValue(item, out GameObject shown) || shown == null || panel.Dirty)
        {
            if (shown != null)
            {
                Object.Destroy(shown);
            }

            shown = Build(hints, item, panel);
            Panels[item] = shown;
        }

        ModLog.Every("KeyHintPanels.BuiltPanel", CoreLog.Normal, $"KeyHintPanels.BuiltPanel({item}): returns {CoreLog.Shown(shown)}");
        return shown;
    }

    /// <summary>
    ///     KeyHints.UpdateHints prefix: true = let the game draw its own hints (no panel for the item in hand).
    /// </summary>
    internal static bool Update(KeyHints hints)
    {
        string item = ItemInHand(hints);
        KyKeyHints.Panel panel = item == null ? null : KyKeyHints.For(item);
        bool gameHints = panel == null || _baseKey == null || _owner != hints;
        if (gameHints)
        {
            HideOthers(null);
            if (CoreLog.Due("KeyHintPanels.Update", CoreLog.Normal))
            {
                ModLog.Every("KeyHintPanels.Update", CoreLog.Normal,
                    $"KeyHintPanels.Update: item {item ?? "<none>"} - game hints (panel={panel != null}, " +
                    $"template={_baseKey != null})");
            }

            return gameHints;
        }

        GameObject shown = BuiltPanel(hints, item, panel);

        if (!shown.activeSelf)
        {
            Activate(hints, item, panel, shown);
        }

        if (CoreLog.Due("KeyHintPanels.Update:own", CoreLog.Normal))
        {
            ModLog.Every("KeyHintPanels.Update:own", CoreLog.Normal,
                $"KeyHintPanels.Update: own panel for '{item}' - game hints skipped");
        }

        return !shown.activeSelf;
    }

    // every panel of ours except `keep` goes away (keep = null: all of them)
    private static void HideOthers(GameObject keep)
    {
        if (CoreLog.Due("KeyHintPanels.HideOthers", CoreLog.Normal))
        {
            ModLog.Every("KeyHintPanels.HideOthers", CoreLog.Normal, "KeyHintPanels.HideOthers");
        }

        foreach (GameObject go in Panels.Values)
        {
            if (go != null && go != keep)
            {
                go.SetActive(false);
            }
        }
    }

    // our panel takes the place of the game hints
    private static void Activate(KeyHints hints, string item, KyKeyHints.Panel panel, GameObject shown)
    {
        hints.m_buildHints.SetActive(false);
        hints.m_combatHints.SetActive(false);
        hints.m_inventoryHints.SetActive(false);
        hints.m_inventoryWithContainerHints.SetActive(false);
        hints.m_fishingHints.SetActive(false);
        HideOthers(shown);
        shown.SetActive(true);
        ModLog.Verbose(
            $"KeyHintPanels: panel for '{item}' shown ({panel.Hints.Length} key(s), gamepad " +
            $"active {ZInput.IsGamepadActive()})");
    }

    /// <summary>
    ///     Test hook kc.keyHintRows (D-176): the panel on screen as "item I; keys: k1 | k2; pad: p1 | p2; layouts L"
    ///     (the texts of both sides, also the hidden one; L = layout entries left on the panel, each pointing at a live
    ///     object), or "no panel shown".
    /// </summary>
    internal static string Describe()
    {
        foreach (KeyValuePair<string, GameObject> p in Panels)
        {
            if (p.Value == null || !p.Value.activeSelf)
            {
                continue;
            }

            UIInputHint input = p.Value.GetComponent<UIInputHint>();

            string Side(GameObject side)
            {
                ModLog.Every("KeyHintPanels.Side:212", CoreLog.Brief, "KeyHintPanels.Side");
                return side == null
                    ? "<none>"
                    : string.Join(" | ", side.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text));
            }

            int live = input == null ? 0 : input.m_inputLayoutSettings.Count(e => e != null && e.m_hintObject != null);
            int all = input == null ? 0 : input.m_inputLayoutSettings.Count;
            string text =
                $"item {p.Key}; keys: {Side(input?.m_mouseKeyboardHint)}; pad: {Side(input?.m_gamepadHint)}; " +
                $"layouts {live}/{all} live";
            ModLog.Verbose($"KeyHintPanels.Describe: {text}");
            return text;
        }

        ModLog.Verbose($"KeyHintPanels.Describe: no panel shown ({Panels.Count} built)");
        return "no panel shown";
    }

    private static bool CannotAim(Player p) => p == null || p.IsDead() || Game.IsPaused();

    private static bool ChatOrInventoryOpen()
        => (Chat.instance != null && Chat.instance.IsChatDialogWindowVisible()) || InventoryGui.IsVisible();

    private static string ItemInHand(KeyHints hints)
    {
        Player p = Player.m_localPlayer;
        bool blocked = !HintsEnabled(hints) || CannotAim(p) || ChatOrInventoryOpen();
        ItemDrop.ItemData data = blocked ? null : p.GetCurrentWeapon();
        string name = data == null || data.m_dropPrefab == null ? null : data.m_dropPrefab.name;
        if (CoreLog.Due("KeyHintPanels.ItemInHand", CoreLog.Normal))
        {
            ModLog.Every("KeyHintPanels.ItemInHand", CoreLog.Normal,
                $"KeyHintPanels.ItemInHand: blocked={blocked} -> {name ?? "<none>"}");
        }

        return name;
    }

    private static void ClearChildren(Transform[] sides)
    {
        ModLog.Verbose($"KeyHintPanels.ClearChildren({sides.Length} side(s))");
        foreach (Transform t in sides)
        {
            foreach (Transform child in t)
            {
                Object.Destroy(child.gameObject);
            }
        }
    }

    private static int FillRows(KyKeyHints.Panel panel, Transform keys, Transform pad, Transform padMouse)
    {
        int padRows = 0;
        foreach (KyKeyHint hint in panel.Hints)
        {
            if (keys != null)
            {
                AddKeyRow(keys, hint);
            }

            if (pad != null && AddPadRow(pad, hint))
            {
                padRows++;
            }

            if (padMouse != null)
            {
                AddPadRow(padMouse, hint);
            }
        }

        ModLog.Verbose($"KeyHintPanels.FillRows: returns {padRows}");
        return padRows;
    }

    private static GameObject Build(KeyHints hints, string item, KyKeyHints.Panel panel)
    {
        GameObject root = Object.Instantiate(hints.m_buildHints, hints.transform, false);
        root.name = $"KydlCore_KeyHints_{item}";
        UIInputHint input = root.GetComponent<UIInputHint>();
        Transform keys = input?.m_mouseKeyboardHint?.transform;
        Transform pad = input?.m_gamepadHint?.transform;
        Transform padMouse = input?.m_gamepadMouseHint?.transform;
        Transform[] sides = new[] { keys, pad, padMouse }.Where(x => x != null).ToArray();
        int dropped = DropDeadLayouts(input, sides);
        ClearChildren(sides);
        int padRows = FillRows(panel, keys, pad, padMouse);

        root.SetActive(false);
        panel.Dirty = false;
        ModLog.Verbose(
            $"KeyHintPanels.Build: panel for '{item}' with {panel.Hints.Length} row(s), {dropped} dead layout " +
            $"entr(ies) dropped, {padRows} gamepad row(s): "
            + string.Join(", ", panel.Hints.Select(h => $"{KeyText(h)}/{PadGlyph(h)}={h.Hint}")));
        ModLog.Check("KeyHintPanels: gamepad rows built", padRows,
            pad != null && _basePad != null ? panel.Hints.Length : 0, 0, "rows");
        return root;
    }

    // UIInputHint.UpdateInputHints reads m_hintObject.transform.parent of every m_inputLayoutSettings entry: entries
    // that point into the emptied sides would be destroyed objects there (the NullReferenceException of D-176). Only
    // those are dropped; anything else on the panel stays.
    private static int DropDeadLayouts(UIInputHint input, Transform[] sides)
    {
        if (input == null || input.m_inputLayoutSettings == null)
        {
            ModLog.Verbose("KeyHintPanels.DropDeadLayouts: no UIInputHint layout list - returns 0");
            return 0;
        }

        int before = input.m_inputLayoutSettings.Count;
        input.m_inputLayoutSettings.RemoveAll(e =>
            e == null || e.m_hintObject == null || sides.Any(s => e.m_hintObject.transform.IsChildOf(s)));
        int dropped = before - input.m_inputLayoutSettings.Count;
        ModLog.Verbose(
            $"KeyHintPanels.DropDeadLayouts: {before} layout entr(ies), {dropped} " +
            $"dropped, {input.m_inputLayoutSettings.Count} kept");
        return dropped;
    }

    private static void AddKeyRow(Transform keys, KyKeyHint hint)
    {
        if (CoreLog.On)
        {
            ModLog.Every("KeyHintPanels.AddKeyRow", CoreLog.Brief, $"KeyHintPanels.AddKeyRow(keys={keys}, hint={hint})");
        }

        GameObject row = Object.Instantiate(_baseKey, keys, false);
        row.name = hint.Key != null ? hint.Key.Definition.Key : hint.Button;
        SetText(row.transform.Find("key_bkg/Key"), KeyText(hint));
        SetText(row.transform.Find("Text"), Localized(hint.Hint));
        row.SetActive(true);
    }

    private static bool AddPadRow(Transform pad, KyKeyHint hint)
    {
        if (_basePad == null)
        {
            ModLog.Verbose($"KeyHintPanels.AddPadRow: no gamepad row template - '{hint.Hint}' has no gamepad row");
            return _basePad != null;
        }

        GameObject row = Object.Instantiate(_basePad, pad, false);
        row.name = $"KydlCore_Pad_{hint.Hint}";
        TMP_Text text = row.GetComponentInChildren<TMP_Text>(true);
        if (text != null && Localization.instance != null)
        {
            Localization.instance
                .RemoveTextFromCache(text); // the copy must not be re-localized back to the build-menu text
        }

        bool set = SetText(text != null ? text.transform : null,
            KeyHintRules.PadRowText(Localized(hint.Hint), PadGlyph(hint)));
        row.SetActive(true);
        {
            bool addPadRow = set;
            if (CoreLog.On)
            {
                ModLog.Every("KeyHintPanels.AddPadRow:193", CoreLog.Brief,
                    $"KeyHintPanels.AddPadRow: returns {addPadRow} (line 193)");
            }

            return addPadRow;
        }
    }

    /// <summary>
    ///     The gamepad glyph of a row (the game's sprite text of the bound gamepad key); the keyboard key when the row
    ///     has no gamepad button.
    /// </summary>
    internal static string PadGlyph(KyKeyHint hint)
    {
        if (hint.PadCombo != null)
        {
            string combo = hint.PadCombo.Glyphs();
            if (CoreLog.On)
            {
                ModLog.Verbose($"KeyHintPanels.PadGlyph: '{hint.Hint}' combo {hint.PadCombo.Id} -> '{combo}'");
            }

            return combo;
        } // D-177

        string binding = KeyHintRules.PadBinding(hint.Key != null ? null : hint.Button, hint.GamepadButton);
        string glyph = binding == null || Localization.instance == null
            ? ""
            : Localization.instance.GetBoundKeyString(binding, true);
        if (string.IsNullOrEmpty(glyph))
        {
            glyph = KeyText(hint);
        }

        if (CoreLog.On)
        {
            ModLog.Verbose($"KeyHintPanels.PadGlyph: '{hint.Hint}' binding {binding ?? "<none>"} -> '{glyph}'");
        }

        return glyph;
    }

    private static string Localized(string text)
    {
        string result = text != null && text.StartsWith("$", StringComparison.Ordinal) && Localization.instance != null
            ? Localization.instance.Localize(text)
            : text ?? "";
        if (CoreLog.On)
        {
            ModLog.Verbose($"KeyHintPanels.Localized: '{text}' -> '{result}'");
        }

        return result;
    }

    private static string KeyText(KyKeyHint hint)
    {
        string text;
        if (hint.Key != null)
        {
            text = hint.Key.Value.ToString();
        }
        else
        {
            text = ZInput.instance == null ? hint.Button : ZInput.instance.GetBoundKeyString(hint.Button, true);
        }

        if (string.IsNullOrEmpty(text))
        {
            text = hint.Button;
        }

        if (text.StartsWith("$", StringComparison.Ordinal) && Localization.instance != null)
        {
            text = Localization.instance.Localize(text);
        }

        if (CoreLog.On)
        {
            ModLog.Verbose(
                $"KeyHintPanels.KeyText: button '{hint.Button}', key setting={hint.Key != null} -> '{text}'");
        }

        return text;
    }

    private static bool SetText(Transform t, string text)
    {
        if (t == null)
        {
            ModLog.Verbose(
                $"KeyHintPanels.SetText: no child for '{text}' (the build-hint row changed in a game update?)");
            return t != null;
        }

        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp != null)
        {
            tmp.text = text;
        }

        Text ui = tmp == null ? t.GetComponent<Text>() : null;
        if (ui != null)
        {
            ui.text = text;
        }

        bool set = tmp != null || ui != null;
        if (CoreLog.On)
        {
            ModLog.Verbose($"KeyHintPanels.SetText: '{t.name}' = '{text}' (set={set})");
        }

        return set;
    }
}
