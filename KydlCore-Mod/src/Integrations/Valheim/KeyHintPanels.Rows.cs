// KeyHintPanels.Rows.cs - the key and gamepad rows of a key-hint panel (split from KeyHintPanels)

using System;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace KydlCore.Integrations.Valheim;

internal static partial class KeyHintPanels
{
    private static void AddKeyRow(Transform keys, KyKeyHint hint)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.AddKeyRow", CoreLog.Brief,
                $"KeyHintPanels.AddKeyRow(keys={keys}, hint={hint})");
        }

        GameObject row = Object.Instantiate(_baseKey, keys, false);
        string shortcut = hint.Shortcut != null ? hint.Shortcut.Id : hint.Button;
        row.name = hint.Key != null ? hint.Key.Definition.Key : shortcut;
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
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyHintPanels.AddPadRow:193", CoreLog.Brief,
                    $"KeyHintPanels.AddPadRow: returns {addPadRow} (line 59)");
            }

            {
                bool addPadRowResult = addPadRow;
                if (CoreLog.IsOn())
                {
                    ModLog.Every("KeyHintPanels.AddPadRow:62", CoreLog.Brief,
                        $"KeyHintPanels.AddPadRow: returns {addPadRowResult} (line 62)");
                }

                return addPadRowResult;
            }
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
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KeyHintPanels.PadGlyph: '{hint.Hint}' combo {hint.PadCombo.Id} -> '{combo}'");
            }

            {
                string padGlyph = combo;
                if (CoreLog.IsOn())
                {
                    ModLog.Every("KeyHintPanels.PadGlyph:80", CoreLog.Brief,
                        $"KeyHintPanels.PadGlyph: returns {padGlyph} (line 80)");
                }

                return padGlyph;
            }
        } // D-177

        string bound = BoundGlyph(hint);
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyHintPanels.PadGlyph:bound", CoreLog.Brief,
                $"KeyHintPanels.PadGlyph: returns {bound}");
        }

        return bound;
    }

    private static string BoundGlyph(KyKeyHint hint)
    {
        string binding = KeyHintRules.PadBinding(hint.Key != null ? null : hint.Button, hint.GamepadButton);
        string glyph = binding == null || Localization.instance == null
            ? ""
            : Localization.instance.GetBoundKeyString(binding, true);
        if (string.IsNullOrEmpty(glyph))
        {
            glyph = KeyText(hint);
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KeyHintPanels.PadGlyph: '{hint.Hint}' binding {binding ?? "<none>"} -> '{glyph}'");
        }

        {
            string padGlyphResult = glyph;
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyHintPanels.PadGlyph:97", CoreLog.Brief,
                    $"KeyHintPanels.PadGlyph: returns {padGlyphResult} (line 97)");
            }

            return padGlyphResult;
        }
    }

    private static string Localized(string text)
    {
        string result = text != null && text.StartsWith("$", StringComparison.Ordinal) && Localization.instance != null
            ? Localization.instance.Localize(text)
            : text ?? "";
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KeyHintPanels.Localized: '{text}' -> '{result}'");
        }

        {
            string localizedResult = result;
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyHintPanels.Localized:110", CoreLog.Brief,
                    $"KeyHintPanels.Localized: returns {localizedResult} (line 110)");
            }

            return localizedResult;
        }
    }

    private static string KeyText(KyKeyHint hint)
    {
        string text;
        if (hint.Key != null)
        {
            text = hint.Key.Value.ToString();
        }
        else if (hint.Shortcut != null)
        {
            text = hint.Shortcut.Label();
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

        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KeyHintPanels.KeyText: button '{hint.Button}', key setting={hint.Key != null} -> '{text}'");
        }

        {
            string keyText = text;
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyHintPanels.KeyText:141", CoreLog.Brief,
                    $"KeyHintPanels.KeyText: returns {keyText} (line 141)");
            }

            return keyText;
        }
    }

    private static bool SetText(Transform t, string text)
    {
        if (t == null)
        {
            ModLog.Verbose(
                $"KeyHintPanels.SetText: no child for '{text}' (the build-hint row changed in a game update?)");
            {
                bool setText = t != null;
                if (CoreLog.IsOn())
                {
                    ModLog.Every("KeyHintPanels.SetText:150", CoreLog.Brief,
                        $"KeyHintPanels.SetText: returns {setText} (line 150)");
                }

                return setText;
            }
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
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KeyHintPanels.SetText: '{t.name}' = '{text}' (set={set})");
        }

        {
            bool setTextResult = set;
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyHintPanels.SetText:171", CoreLog.Brief,
                    $"KeyHintPanels.SetText: returns {setTextResult} (line 171)");
            }

            return setTextResult;
        }
    }
}
