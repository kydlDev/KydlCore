// ConfigPage.Controls.cs - ConfigPage, part 2 (G04 class size, KydlCore 1.1.2): the control builders - slider, toggle,
// dropdown, rebind b

using System;
using System.Collections.Generic;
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
    private const float BoxedValue160 = 160f;
    private const int MinHeight24 = 24;
    private const int Width46 = 46;
    private const int MarginLeft8 = 8;

    private VisualElement MakeControl(ConfigEntryBase entry, string key, ControlKind kind,
        (double Min, double Max) range,
        IList<string> list)
    {
        Type type = entry.SettingType;
        VisualElement made;
        switch (kind)
        {
            case ControlKind.Toggle:
                made = Toggle(entry, key);
                break;
            case ControlKind.Slider:
                made = Slider(entry, range.Min, range.Max);
                break;
            case ControlKind.Number:
                made = Sized(
                    Follow(entry,
                        UiControls.TextField(ConfigControlMap.Format(type, entry.BoxedValue), TextMax,
                            t => Write(entry, ConfigControlMap.Parse(type, t))),
                        () => ConfigControlMap.Format(type, entry.BoxedValue)), BoxedValue160, "kydl-text");
                break;
            case ControlKind.Text:
                // the key of the config file: the shown name may be translated
                made = ConfigControlMap.IsWebhook(entry.Definition.Key, (string)entry.BoxedValue)
                    ? WebhookBox(entry)
                    : TextBox(entry);
                break;
            default:
                made = MakeChoice(entry, kind, list);
                break;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("ConfigPage.MakeControl", CoreLog.Brief,
                $"ConfigPage.MakeControl: returns {CoreLog.Shown(made)}");
        }

        return made;
    }

    /// A text box as wide as its text needs, a longer text goes on in the next line; it follows what the player types.
    private VisualElement TextBox(ConfigEntryBase entry)
    {
        string text = (string)entry.BoxedValue;
        float width = ConfigControlMap.TextWidth(text);
        TextField field = Follow(entry, UiControls.TextField(text, TextMax,
            t => Write(entry, ConfigControlMap.OneLine(t))), () => (string)entry.BoxedValue);
        WrapText(field, WhiteSpace.Normal);
        field.RegisterValueChangedCallback(e =>
        {
            float pageScale = field.style.width.value.value / width; // the page scales every size after it is built
            string line = ConfigControlMap.OneLine(e.newValue);
            width = ConfigControlMap.TextWidth(line);
            field.style.width = width * pageScale;
            if (line != e.newValue)
            {
                field.SetValueWithoutNotify(line); // Enter or a pasted line break: a setting is one line
            }
        });
        VisualElement box = Sized(field, width, "kydl-text");
        if (CoreLog.IsOn())
        {
            ModLog.Every("ConfigPage.TextBox", CoreLog.Brief,
                $"ConfigPage.TextBox: returns {CoreLog.Shown(box)} ({width} wide)");
        }

        return box;
    }

    /// The box of a webhook address: hidden until the player opens the eye (user 2026-12-23).
    private WebhookField WebhookBox(ConfigEntryBase entry)
    {
        var box = new WebhookField(UiControls.TextField((string)entry.BoxedValue, TextMax,
            t => Write(entry, ConfigControlMap.OneLine(t))));
        _followers[entry] = () => box.Show((string)entry.BoxedValue);
        ModLog.Verbose($"ConfigPage.WebhookBox: {entry.Definition.Section} / {entry.Definition.Key}, {box.State}");
        return box;
    }

    /// The text wraps inside the box and the box gets as high as its lines (or stays on one line: NoWrap).
    internal static void WrapText(TextField field, WhiteSpace wrap)
    {
        field.multiline = true;
        field.style.whiteSpace = wrap;
        field.style.height = StyleKeyword.Auto;
        VisualElement input = field.Q(className: TextField.inputUssClassName) ?? field;
        input.style.whiteSpace = wrap;
        input.style.height = StyleKeyword.Auto;
        field.Query<TextElement>().ForEach(t => t.style.whiteSpace = wrap);
        ModLog.Verbose($"ConfigPage.WrapText(field={CoreLog.Shown(field)}, wrap={wrap})");
    }

    private VisualElement MakeChoice(ConfigEntryBase entry, ControlKind kind, IList<string> list)
    {
        VisualElement made;
        switch (kind)
        {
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

        if (CoreLog.IsOn())
        {
            ModLog.Every("ConfigPage.MakeChoice", CoreLog.Brief,
                $"ConfigPage.MakeChoice: returns {CoreLog.Shown(made)}");
        }

        return made;
    }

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
        VisualElement made = MakeControl(entry, key, ConfigControlMap.Classify(type, hasRange, list.Count > 0),
            (min, max), list);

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
        slider.style.minHeight = MinHeight24;
        TextField input = slider.Q<TextField>(); // the number box: narrower and lower (user 2026-10-30, D-061)
        if (input != null)
        {
            input.style.width = Width46;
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
        sw.style.marginLeft = MarginLeft8;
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
            button.text = Loc.T("kydlcore_key_press");
            KeyCapture.Begin(shortcut, (main, mods) =>
            {
                Write(entry, shortcut ? new KeyboardShortcut(main, mods.ToArray()) : main);
                button.text = shown();
                ShowKeyNotes(entry);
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
            ModLog.Every("ConfigPage.ColorEditor", CoreLog.Brief,
                $"ConfigPage.ColorEditor(entry={CoreLog.Shown(entry)})");
        }

        var now = (Color)entry.BoxedValue;
        (VisualElement picker, _) = UiControls.ColorPicker($"#{ColorUtility.ToHtmlStringRGB(now)}", hex =>
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c))
            {
                if (CoreLog.Due("ConfigPage.ColorEditor:375", CoreLog.Brief))
                {
                    ModLog.Every("ConfigPage.ColorEditor:375", CoreLog.Brief,
                        "ConfigPage.ColorEditor: returns (line 375)");
                }

                return;
            }

            c.a = ((Color)entry.BoxedValue).a; // the picker has no alpha: keep the entry's
            Write(entry, c);
        });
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
                ModLog.Every("ConfigPage.Write:386", CoreLog.Brief, "ConfigPage.Write: returns (line 386)");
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
                ModLog.Every("ConfigPage.Range:399", CoreLog.Brief, "ConfigPage.Range: returns false (line 399)");
            }

            return false;
        }

        PropertyInfo lo = av.GetType().GetProperty("MinValue");
        PropertyInfo hi = av.GetType().GetProperty("MaxValue");
        if (lo == null || hi == null)
        {
            if (CoreLog.Due("ConfigPage.Range:402", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.Range:402", CoreLog.Brief, "ConfigPage.Range: returns false (line 402)");
            }

            return false;
        }

        min = Convert.ToDouble(lo.GetValue(av, null));
        max = Convert.ToDouble(hi.GetValue(av, null));
        {
            if (CoreLog.Due("ConfigPage.Range:405", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.Range:405", CoreLog.Brief, "ConfigPage.Range: returns true (line 405)");
            }

            return true;
        }
    }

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
                ModLog.Every("ConfigPage.ListOf:412", CoreLog.Brief,
                    "ConfigPage.ListOf: returns an empty list (line 412)");
            }

            return Array.Empty<string>();
        }

        PropertyInfo p = av.GetType().GetProperty("AcceptableValues");
        string[] values = (p == null ? null : p.GetValue(av, null) as string[]) ?? Array.Empty<string>();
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
