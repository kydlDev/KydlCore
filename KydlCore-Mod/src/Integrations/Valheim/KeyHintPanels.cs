// KeyHintPanels.cs - Draws the KyKeyHints panels (D-104, D-176): the game's build-hints panel is cloned and emptied,
// then filled wi

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KydlCore.Integrations.Valheim;

/// <summary>
///     Draws the KyKeyHints panels (D-104, D-176): the game's build-hints panel is cloned and emptied, then filled with
///     one keyboard row per hint (a copy of the build hints' "Place" row) and one gamepad row per hint (a copy of a
///     build-hints gamepad text row, in the game's own gamepad-hint format). The game's UIInputHint on the clone shows
///     the keyboard or the gamepad side. Game code: tested in game (GunPowdered keyHintTexts / keyHintPad hooks).
/// </summary>
internal static partial class KeyHintPanels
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
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyHintPanels.EnsureTemplate", CoreLog.Brief,
                    $"KeyHintPanels.EnsureTemplate({name}): returns the kept copy ({current != null})");
            }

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
        _baseKey = EnsureTemplate(_baseKey, PlaceRow(input), "KydlCore_KeyHintRow");
        GameObject padRow = PadTemplate(hints, input?.m_gamepadHint?.transform);
        _basePad = EnsureTemplate(_basePad, padRow, "KydlCore_KeyHintPadRow");

        if (!_layoutHooked)
        {
            ZInput.OnInputLayoutChanged += OnLayoutChanged; // the gamepad glyphs follow the controller layout (D-176)
            _layoutHooked = true;
        }

        ModLog.Verbose(StartText(padRow));
        bool start = _baseKey != null;
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.Start:51", CoreLog.Brief, $"KeyHintPanels.Start: returns {start}");
        }

        return start;
    }

    private static GameObject PlaceRow(UIInputHint input)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.PlaceRow", CoreLog.Brief,
                $"KeyHintPanels.PlaceRow(input={CoreLog.Shown(input)})");
        }

        GameObject result = input?.m_mouseKeyboardHint?.transform.Find("Place")?.gameObject;

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.PlaceRow:returns", CoreLog.Brief,
                $"KeyHintPanels.PlaceRow: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    private static string StartText(GameObject padRow)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.StartText", CoreLog.Brief,
                $"KeyHintPanels.StartText(padRow={CoreLog.Shown(padRow)})");
        }

        string result = "KeyHintPanels.Start: keyboard row template " +
                        (_baseKey != null ? "ready" : "NOT found (build hints have no 'Place' row)") +
                        ", gamepad row template " + (_basePad != null ? $"ready ('{padRow?.name}')" : NoPadRowText);

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.StartText:returns", CoreLog.Brief,
                $"KeyHintPanels.StartText: returns {CoreLog.Shown(result)}");
        }

        return result;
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

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.BuiltPanel", CoreLog.Normal,
                $"KeyHintPanels.BuiltPanel({item}): returns {CoreLog.Shown(shown)}");
        }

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
        string text = "no panel shown";
        foreach (KeyValuePair<string, GameObject> p in Panels)
        {
            if (p.Value != null && p.Value.activeSelf)
            {
                text = $"item {p.Key}; {DescribePanel(p.Value.GetComponent<UIInputHint>())}";
                break;
            }
        }

        ModLog.Verbose($"KeyHintPanels.Describe: {text} ({Panels.Count} built)");
        return text;
    }

    private static string DescribePanel(UIInputHint input)
    {
        string described = "keys: <none>; pad: <none>; layouts 0/0 live";
        if (input != null)
        {
            int live = input.m_inputLayoutSettings.Count(e => e != null && e.m_hintObject != null);
            described = $"keys: {TextsOf(input.m_mouseKeyboardHint)}; pad: {TextsOf(input.m_gamepadHint)}; " +
                        $"layouts {live}/{input.m_inputLayoutSettings.Count} live";
        }

        ModLog.Verbose($"KeyHintPanels.DescribePanel: returns {described}");
        return described;
    }

    private static string TextsOf(GameObject side)
    {
        string texts = side == null
            ? "<none>"
            : string.Join(" | ", side.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text));
        ModLog.Verbose($"KeyHintPanels.TextsOf: returns {texts}");
        return texts;
    }

    private static bool CannotAim(Player p)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.CannotAim", CoreLog.Brief, $"KeyHintPanels.CannotAim(p={CoreLog.Shown(p)})");
        }

        bool result = p == null || p.IsDead() || Game.IsPaused();

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.CannotAim:returns", CoreLog.Brief,
                $"KeyHintPanels.CannotAim: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    private static bool ChatOrInventoryOpen()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.ChatOrInventoryOpen", CoreLog.Brief, "KeyHintPanels.ChatOrInventoryOpen()");
        }

        bool result = (Chat.instance != null && Chat.instance.IsChatDialogWindowVisible()) || InventoryGui.IsVisible();

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.ChatOrInventoryOpen:returns", CoreLog.Brief,
                $"KeyHintPanels.ChatOrInventoryOpen: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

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

    private static int FillRows(KyKeyHint[] rows, Transform keys, Transform pad, Transform padMouse)
    {
        int padRows = 0;
        foreach (KyKeyHint hint in rows)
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
        KyKeyHint[] rows = panel.Hints.Where(h => h.Visible == null || h.Visible()).ToArray();
        int padRows = FillRows(rows, keys, pad, padMouse);

        root.SetActive(false);
        panel.Dirty = false;
        ModLog.Verbose(
            $"KeyHintPanels.Build: panel for '{item}' with {rows.Length} of {panel.Hints.Length} row(s), {dropped} " +
            $"dead layout " +
            $"entr(ies) dropped, {padRows} gamepad row(s): "
            + string.Join(", ", rows.Select(h => $"{KeyText(h)}/{PadGlyph(h)}={h.Hint}")));
        ModLog.Check("KeyHintPanels: gamepad rows built", padRows,
            pad != null && _basePad != null ? rows.Length : 0, 0, "rows");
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
}
