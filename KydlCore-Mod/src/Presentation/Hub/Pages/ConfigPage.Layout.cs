// ConfigPage.Layout.cs - KydlCore's text rules for a page a MOD built itself (user 2026-11-16: "KydlCore displays information at the fo

using System;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Ui;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

internal sealed partial class ConfigPage : IDisposable
{
    private const string LogConfigPageEnforceTextReturnsLine221 = "ConfigPage.EnforceText: returns (line 221)";
    private const string LogConfigPageInsideInputReturnsTrueLine = "ConfigPage.InsideInput: returns true (line 240)";
    private const string LogConfigPageInsideInputReturnsFalseLine = "ConfigPage.InsideInput: returns false (line 241)";
    private const string LogConfigPageScaleFonts249 = "ConfigPage.ScaleFonts:249";
    private const string LogConfigPageScaleFontsReturnsLine249 = "ConfigPage.ScaleFonts: returns (line 249)";

    // One line: the name on the left, the control right of it at the size of its content (a drop-down is only as wide
    // as its text); only a slider / colour editor stretches. The name does not wrap.
    private static VisualElement Row(string label, VisualElement control)
    {
        if (CoreLog.Due("ConfigPage.Row", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Row", CoreLog.Brief,
                $"ConfigPage.Row(label={CoreLog.Shown(label)}, control={CoreLog.Shown(control)})");
        }

        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.Center;
        r.style.flexShrink = 0;
        r.style.marginTop = 4;
        r.style.marginBottom = 4;
        Label l = UiKit.Label(label, UiKit.NameSize, UiKit.NameColor);
        // the name takes the width its text needs; only when the text would run into the slider (the slider keeps
        // SliderMinWidth) the name is cut with "..." (user 2026-11-04: "..." only when the text really collides with
        // the slider)
        l.style.flexGrow = 0;
        l.style.flexShrink = 1;
        l.style.minWidth = 0;
        l.style.whiteSpace = WhiteSpace.NoWrap;
        l.style.overflow = Overflow.Hidden;
        l.style.textOverflow = TextOverflow.Ellipsis;
        l.style.marginRight = 8;
        l.tooltip = label;
        r.Add(l);
        bool stretch = control.name == "kydl-slider" || control.name == "kydl-color";
        bool textBox = control.name == "kydl-text";
        control.style.flexGrow = stretch ? 1f : 0f;
        control.style.flexShrink =
            textBox
                ? 1f
                // a text box gives way when the panel is narrow; its text is clipped inside; a slider keeps its
                // minimum, the NAME gives way
                : 0f;
        if (stretch)
        {
            control.style.minWidth = SliderMinWidth;
        }
        else if (textBox)
        {
            control.style.minWidth = 60;
        }

        if (!stretch)
        {
            control.style.alignSelf = Align.FlexStart;
            control.style.marginLeft = StyleKeyword.Auto;
        } // value fields sit at the right edge (D-062)
        else
        {
            control.style.marginLeft =
                Length.Percent(
                    // user 2026-11-04: ~10 % shorter sliders and a gap to the name (percent of the row ~ 10 % of the
                    // slider)
                    SliderGapPercent);
        }

        r.Add(control);
        {
            VisualElement rowResult = r;
            if (CoreLog.Due("ConfigPage.Row:182", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.Row:182", CoreLog.Brief,
                    $"ConfigPage.Row: returns {CoreLog.Shown(rowResult)} (line 182)");
            }

            return rowResult;
        }
    }

    // The text in the value fields (number / text box, drop-down, colour editor) has the size of the drop-down text
    // (the "F9" of PoolMenuKey, the kit's FontSize), with a small margin inside the box (user 2026-10-30, D-063). The
    // page scale is applied afterwards.
    private static void Compact(VisualElement control)
    {
        if (CoreLog.Due("ConfigPage.Compact", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Compact", CoreLog.Brief, $"ConfigPage.Compact(control={CoreLog.Shown(control)})");
        }

        control.Query<VisualElement>().ForEach(e =>
        {
            if (e.style.fontSize.keyword == StyleKeyword.Undefined && e.style.fontSize.value.value > 0f)
            {
                e.style.fontSize = UiKit.FontSize;
            }
        });
        control.Query<TextField>().ForEach(f =>
        {
            VisualElement input = f.Q(className: TextField.inputUssClassName) ?? f;
            UiKit.Pad(input, 1, 5);
            input.style.fontSize = UiKit.FontSize;
            f.style.overflow =
                Overflow.Hidden; // long text (a webhook URL) is clipped by the box, not drawn past its border
            input.style.overflow = Overflow.Hidden;
            input.style.minWidth = 0;
            f.Query<TextElement>().ForEach(t =>
            {
                t.style.overflow = Overflow.Hidden;
                t.style.flexShrink = 1;
                t.style.minWidth = 0;
            });
        });
        control.Query<Button>().ForEach(b => UiKit.Pad(b, 1, 5));
    }

    /// <summary>
    ///     KydlCore's text rules for a page a MOD built itself (user 2026-11-16: "KydlCore displays information at the
    ///     font sizes / font families set in it at all times, it always overrides"): every text is scaled like
    ///     KydlCore's own pages, and a font a mod set on an element is taken off again, so the panel's own font shows.
    ///     Safe to repeat (see ScaleFonts).
    /// </summary>
    internal static void EnforceText(VisualElement root)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"ConfigPage.EnforceText(root={CoreLog.Shown(root)})");
        }

        if (root == null)
        {
            if (CoreLog.On)
            {
                ModLog.Verbose(LogConfigPageEnforceTextReturnsLine221);
            }

            return;
        }

        ScaleFonts(root);
        root.Query<VisualElement>().ForEach(e =>
        {
            if (e.style.unityFontDefinition.keyword == StyleKeyword.Undefined)
            {
                e.style.unityFontDefinition = StyleKeyword.Null;
            }

            if (e.style.unityFont.keyword == StyleKeyword.Undefined)
            {
                e.style.unityFont = StyleKeyword.Null;
            }

            // text colours (user 2026-11-16: the colours of setting names and options are KydlCore's, never a mod's): a
            // text colour that is not one of KydlCore's own is replaced - the value colour inside an input box, the
            // name colour everywhere else
            StyleColor colour = e.style.color;
            bool text = e is TextElement || e is TextField;
            if (text && colour.keyword == StyleKeyword.Undefined && !e.ClassListContains(UiKit.ChipClass) &&
                !ThemeColours.IsOwn(colour.value))
            {
                e.style.color = InsideInput(e) ? UiKit.ValueColor : UiKit.NameColor;
            }
        });
    }

    private static bool InsideInput(VisualElement e)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"ConfigPage.InsideInput(e={CoreLog.Shown(e)})");
        }

        for (VisualElement at = e; at != null; at = at.parent)
        {
            if (at is TextField)
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogConfigPageInsideInputReturnsTrueLine);
                }

                return true;
            }
        }

        {
            if (CoreLog.On)
            {
                ModLog.Verbose(LogConfigPageInsideInputReturnsFalseLine);
            }

            return false;
        }
    }

    internal static void ScaleFonts(VisualElement root)
    {
        if (CoreLog.Due("ConfigPage.ScaleFonts", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.ScaleFonts", CoreLog.Brief, $"ConfigPage.ScaleFonts(root={CoreLog.Shown(root)})");
        }

        root.Query<VisualElement>().ForEach(e =>
        {
            if (e.ClassListContains(ScaledClass))
            {
                if (CoreLog.Due("ConfigPage.ScaleFonts:249", CoreLog.Brief))
                {
                    ModLog.Every(LogConfigPageScaleFonts249, CoreLog.Brief, LogConfigPageScaleFontsReturnsLine249);
                }

                return;
            }

            StyleLength fs = e.style.fontSize;
            if (fs.keyword == StyleKeyword.Undefined && fs.value.value > 0f)
            {
                e.style.fontSize = fs.value.value * FontScale;
                e.AddToClassList(ScaledClass);
            }
        });
    }
}
