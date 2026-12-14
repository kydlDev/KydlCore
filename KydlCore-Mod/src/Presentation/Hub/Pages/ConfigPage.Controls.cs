// ConfigPage.Controls.cs - ConfigPage, part 2 (G04 class size, KydlCore 1.1.2): the control builders - slider, toggle, dropdown, rebind b

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>
///     ConfigPage, part 2 (G04 class size, KydlCore 1.1.2): the control builders - slider, toggle, dropdown, rebind
///     button, colour editor - and the write-back.
/// </summary>
internal sealed partial class ConfigPage
{
    private const string LogPressAKeyEscCancels = "Press a key...  (Esc cancels)";
    private const string LogConfigPageColorEditor375 = "ConfigPage.ColorEditor:375";
    private const string LogConfigPageColorEditorReturnsLine375 = "ConfigPage.ColorEditor: returns (line 375)";
    private const string LogConfigPageWrite386 = "ConfigPage.Write:386";
    private const string LogConfigPageWriteReturnsLine386 = "ConfigPage.Write: returns (line 386)";
    private const string LogConfigPageRange399 = "ConfigPage.Range:399";
    private const string LogConfigPageRangeReturnsFalseLine = "ConfigPage.Range: returns false (line 399)";
    private const string LogConfigPageRange402 = "ConfigPage.Range:402";
    private const string LogConfigPageRangeReturnsFalseLine2 = "ConfigPage.Range: returns false (line 402)";
    private const string LogConfigPageRange405 = "ConfigPage.Range:405";
    private const string LogConfigPageRangeReturnsTrueLine = "ConfigPage.Range: returns true (line 405)";
    private const string LogConfigPageListOf412 = "ConfigPage.ListOf:412";
    private const string LogConfigPageListOfReturnsNullLine = "ConfigPage.ListOf: returns null (line 412)";

    private VisualElement Make(ConfigEntryBase entry, string key)
    {
        if (CoreLog.Due("ConfigPage.Make", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Make", CoreLog.Brief,
                $"ConfigPage.Make(entry={CoreLog.Shown(entry)}, key={CoreLog.Shown(key)})");
        }

        Type type = entry.SettingType;
        double min, max;
        bool hasRange = Range(entry, out min, out max);
        IList<string> list = ListOf(entry);
        VisualElement made;
        switch (ConfigControlMap.Classify(type, hasRange, list != null))
        {
            case ControlKind.Toggle:
                made = Toggle(entry, key);
                break;
            case ControlKind.Slider:
                made = Slider(entry, min, max);
                break;
            case ControlKind.Number:
                made = Sized(
                    Follow(entry,
                        UiControls.TextField(ConfigControlMap.Format(type, entry.BoxedValue), TextMax,
                            t => Write(entry, ConfigControlMap.Parse(type, t))),
                        () => ConfigControlMap.Format(type, entry.BoxedValue)), 160f, "kydl-text");
                break;
            case ControlKind.Text:
                made = Sized(
                    Follow(entry, UiControls.TextField((string)entry.BoxedValue, TextMax, t => Write(entry, t)),
                        () => (string)entry.BoxedValue), 360f, "kydl-text");
                break;
            case ControlKind.Dropdown:
                made = Dropdown(entry, list);
                break;
            case ControlKind.Color:
                made = ColorEditor(entry);
                break;
            case ControlKind.Key:
                made = RebindButton(entry, false);
                break;
            case ControlKind.Shortcut:
                made = RebindButton(entry, true);
                break;
            default:
                made = UiControls.Note(entry.GetSerializedValue());
                break;
        }

        if (CoreLog.Due("ConfigPage.Make:made", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Make:made", CoreLog.Brief, $"ConfigPage.Make: returns {CoreLog.Shown(made)}");
        }

        return made;
    }

    // Registers a text box as the follower of its entry: the box shows the entry's value again when the mod changed it
    // during a write of this page.
    private TextField Follow(ConfigEntryBase entry, TextField field, Func<string> shown)
    {
        if (CoreLog.Due("ConfigPage.Follow", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Follow", CoreLog.Brief,
                $"ConfigPage.Follow(entry={CoreLog.Shown(entry)}, field={CoreLog.Shown(field)}, " +
                $"shown={CoreLog.Shown(shown)})");
        }

        _followers[entry] = () => field.SetValueWithoutNotify(shown() ?? "");
        {
            TextField follow = field;
            if (CoreLog.Due("ConfigPage.Follow:294", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.Follow:294", CoreLog.Brief,
                    $"ConfigPage.Follow: returns {CoreLog.Shown(follow)} (line 294)");
            }

            return follow;
        }
    }

    private static VisualElement Sized(VisualElement box, float width, string name)
    {
        if (CoreLog.Due("ConfigPage.Sized", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Sized", CoreLog.Brief,
                $"ConfigPage.Sized(box={CoreLog.Shown(box)}, width={CoreLog.Shown(width)}, " +
                $"name={CoreLog.Shown(name)})");
        }

        box.name = name;
        box.style.width = width;
        {
            VisualElement sized = box;
            if (CoreLog.Due("ConfigPage.Sized:302", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.Sized:302", CoreLog.Brief,
                    $"ConfigPage.Sized: returns {CoreLog.Shown(sized)} (line 302)");
            }

            return sized;
        }
    }

    private VisualElement Slider(ConfigEntryBase entry, double min, double max)
    {
        if (CoreLog.Due("ConfigPage.Slider", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Slider", CoreLog.Brief,
                $"ConfigPage.Slider(entry={CoreLog.Shown(entry)}, min={CoreLog.Shown(min)}, max={CoreLog.Shown(max)})");
        }

        Type type = entry.SettingType;
        VisualElement slider = UiControls.Slider((float)min, (float)max, Convert.ToSingle(entry.BoxedValue),
            ConfigControlMap.SliderFormat(type), v => Write(entry, ConfigControlMap.Clamp(type, v, min, max)));
        slider.name = "kydl-slider";
        slider.style.minHeight = 24;
        TextField input = slider.Q<TextField>(); // the number box: narrower and lower (user 2026-10-30, D-061)
        if (input != null)
        {
            input.style.width = 46;
        }

        {
            VisualElement sliderResult = slider;
            if (CoreLog.Due("ConfigPage.Slider:314", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.Slider:314", CoreLog.Brief,
                    $"ConfigPage.Slider: returns {CoreLog.Shown(sliderResult)} (line 314)");
            }

            return sliderResult;
        }
    }

    private VisualElement Toggle(ConfigEntryBase entry, string key)
    {
        if (CoreLog.Due("ConfigPage.Toggle", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Toggle", CoreLog.Brief,
                $"ConfigPage.Toggle(entry={CoreLog.Shown(entry)}, key={CoreLog.Shown(key)})");
        }

        VisualElement t = UiControls.Toggle(key, (bool)entry.BoxedValue, on => Write(entry, on));
        t.name = "kydl-toggle";
        // the kit puts the switch before its text; here the text comes first and the switch sits at the right edge
        // (user 2026-10-30, D-061)
        VisualElement sw = t[0], label = t[1];
        t.Insert(0, label);
        label.style.flexGrow = 1;
        sw.style.marginRight = 0;
        sw.style.marginLeft = 8;
        t.style.paddingLeft = 0;
        t.style.marginRight = 0;
        {
            VisualElement toggleResult = t;
            if (CoreLog.Due("ConfigPage.Toggle:328", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.Toggle:328", CoreLog.Brief,
                    $"ConfigPage.Toggle: returns {CoreLog.Shown(toggleResult)} (line 328)");
            }

            return toggleResult;
        }
    }

    private VisualElement Dropdown(ConfigEntryBase entry, IList<string> list)
    {
        if (CoreLog.Due("ConfigPage.Dropdown", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Dropdown", CoreLog.Brief,
                $"ConfigPage.Dropdown(entry={CoreLog.Shown(entry)}, list={CoreLog.Shown(list)})");
        }

        Type type = entry.SettingType;
        IList<string> options = type.IsEnum ? Enum.GetNames(type) : list;
        string current = type.IsEnum ? Enum.GetName(type, entry.BoxedValue) : (string)entry.BoxedValue;
        return UiControls.Dropdown(options, current ?? options.FirstOrDefault() ?? "",
            s => Text(KyConfigTextRules.ValueKey(_modSlug, entry.Definition.Section, entry.Definition.Key, s), s),
            chosen => Write(entry, type.IsEnum ? Enum.Parse(type, chosen) : chosen));
    }

    // Press-to-rebind (user 2026-10-30, D-075): the button shows the key; a click makes it wait ("Press a key..."), the
    // next key pressed is saved (a shortcut takes the Shift / Ctrl / Alt held with it), Escape leaves the setting as it
    // is. KeyCapture does the waiting.
    private VisualElement RebindButton(ConfigEntryBase entry, bool shortcut)
    {
        if (CoreLog.Due("ConfigPage.RebindButton", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.RebindButton", CoreLog.Brief,
                $"ConfigPage.RebindButton(entry={CoreLog.Shown(entry)}, shortcut={CoreLog.Shown(shortcut)})");
        }

        Func<string> shown = () =>
            shortcut
                ? ShortcutLabel((KeyboardShortcut)entry.BoxedValue)
                : KeyCaptureRules.KeyName((KeyCode)entry.BoxedValue);
        Button button = null;
        button = UiControls.Button(shown(), () =>
        {
            button.text = LogPressAKeyEscCancels;
            KeyCapture.Begin(shortcut, (main, mods) =>
            {
                Write(entry, shortcut ? new KeyboardShortcut(main, mods.ToArray()) : main);
                button.text = shown();
            }, () => button.text = shown());
        });
        button.name = "kydl-key";
        {
            Button rebindButton = button;
            if (CoreLog.Due("ConfigPage.RebindButton:358", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.RebindButton:358", CoreLog.Brief,
                    $"ConfigPage.RebindButton: returns {CoreLog.Shown(rebindButton)} (line 358)");
            }

            return rebindButton;
        }
    }

    private static string ShortcutLabel(KeyboardShortcut s)
    {
        if (CoreLog.Due("ConfigPage.ShortcutLabel", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.ShortcutLabel", CoreLog.Brief, $"ConfigPage.ShortcutLabel(s={CoreLog.Shown(s)})");
        }

        {
            string shortcutText = KeyCaptureRules.ShortcutText(s.MainKey, new List<KeyCode>(s.Modifiers));
            if (CoreLog.Due("ConfigPage.ShortcutLabel:364", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.ShortcutLabel:364", CoreLog.Brief,
                    $"ConfigPage.ShortcutLabel: returns {CoreLog.Shown(shortcutText)} (line 364)");
            }

            return shortcutText;
        }
    }

    private VisualElement ColorEditor(ConfigEntryBase entry)
    {
        if (CoreLog.Due("ConfigPage.ColorEditor", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.ColorEditor", CoreLog.Brief, $"ConfigPage.ColorEditor(entry={CoreLog.Shown(entry)})");
        }

        var now = (Color)entry.BoxedValue;
        Action<string> set;
        VisualElement picker = UiControls.ColorPicker($"#{ColorUtility.ToHtmlStringRGB(now)}", hex =>
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c))
            {
                if (CoreLog.Due("ConfigPage.ColorEditor:375", CoreLog.Brief))
                {
                    ModLog.Every(LogConfigPageColorEditor375, CoreLog.Brief, LogConfigPageColorEditorReturnsLine375);
                }

                return;
            }

            c.a = ((Color)entry.BoxedValue).a; // the picker has no alpha: keep the entry's
            Write(entry, c);
        }, out set);
        picker.name = "kydl-color";
        {
            VisualElement colorEditor = picker;
            if (CoreLog.Due("ConfigPage.ColorEditor:380", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.ColorEditor:380", CoreLog.Brief,
                    $"ConfigPage.ColorEditor: returns {CoreLog.Shown(colorEditor)} (line 380)");
            }

            return colorEditor;
        }
    }

    // --- writing and reading entries
    // --------------------------------------------------------------------------------------
    private void Write(ConfigEntryBase entry, object value)
    {
        if (value == null || Equals(entry.BoxedValue, value))
        {
            if (CoreLog.Due("ConfigPage.Write:386", CoreLog.Brief))
            {
                ModLog.Every(LogConfigPageWrite386, CoreLog.Brief, LogConfigPageWriteReturnsLine386);
            }

            return;
        }

        _writing = true;
        _writingEntry = entry;
        try
        {
            entry.BoxedValue = value;
        }
        finally
        {
            _writing = false;
            _writingEntry = null;
        }

        ModLog.Verbose(
            $"ConfigPage: {entry.Definition.Section} / {entry.Definition.Key} = {entry.GetSerializedValue()}");
    }

    private static bool Range(ConfigEntryBase entry, out double min, out double max)
    {
        if (CoreLog.Due("ConfigPage.Range", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Range", CoreLog.Brief, $"ConfigPage.Range(entry={CoreLog.Shown(entry)})");
        }

        min = max = 0;
        AcceptableValueBase av = entry.Description == null ? null : entry.Description.AcceptableValues;
        if (av == null)
        {
            if (CoreLog.Due("ConfigPage.Range:399", CoreLog.Brief))
            {
                ModLog.Every(LogConfigPageRange399, CoreLog.Brief, LogConfigPageRangeReturnsFalseLine);
            }

            return false;
        }

        PropertyInfo lo = av.GetType().GetProperty("MinValue");
        PropertyInfo hi = av.GetType().GetProperty("MaxValue");
        if (lo == null || hi == null)
        {
            if (CoreLog.Due("ConfigPage.Range:402", CoreLog.Brief))
            {
                ModLog.Every(LogConfigPageRange402, CoreLog.Brief, LogConfigPageRangeReturnsFalseLine2);
            }

            return false;
        }

        min = Convert.ToDouble(lo.GetValue(av, null));
        max = Convert.ToDouble(hi.GetValue(av, null));
        {
            if (CoreLog.Due("ConfigPage.Range:405", CoreLog.Brief))
            {
                ModLog.Every(LogConfigPageRange405, CoreLog.Brief, LogConfigPageRangeReturnsTrueLine);
            }

            return true;
        }
    }

    [SuppressMessage("Major Code Smell", "S1168:Empty arrays and collections should be returned instead of null",
        Justification =
            "null means no such list or the file could not be read; callers tell that apart from an empty list")]
    private static IList<string> ListOf(ConfigEntryBase entry)
    {
        if (CoreLog.Due("ConfigPage.ListOf", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.ListOf", CoreLog.Brief, $"ConfigPage.ListOf(entry={CoreLog.Shown(entry)})");
        }

        AcceptableValueBase av = entry.Description == null ? null : entry.Description.AcceptableValues;
        if (av == null)
        {
            if (CoreLog.Due("ConfigPage.ListOf:412", CoreLog.Brief))
            {
                ModLog.Every(LogConfigPageListOf412, CoreLog.Brief, LogConfigPageListOfReturnsNullLine);
            }

            return null;
        }

        PropertyInfo p = av.GetType().GetProperty("AcceptableValues");
        string[] values = p == null ? null : p.GetValue(av, null) as string[];
        {
            string[] listOf = values;
            if (CoreLog.Due("ConfigPage.ListOf:415", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.ListOf:415", CoreLog.Brief,
                    $"ConfigPage.ListOf: returns {CoreLog.Shown(listOf)} (line 415)");
            }

            return listOf;
        }
    }
}
