// KySection.cs - A block of rows under one heading

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine.UIElements;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A block of rows under one heading.</summary>
public sealed class KySection
{
    // read-only from outside (user 2026-11-24): a mod adds rows only through Value(...), Note(...), Slider(...) and the
    // others
    private readonly List<KyRow> _rows = new();

    /// <summary>Made by <see cref="KyPage.Section" />.</summary>
    internal KySection(string title)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KySection.KySection:18", CoreLog.Brief, "KySection.KySection");
        }

        Title = title ?? "";
    }

    /// <summary>The heading ("" = none).</summary>
    public string Title { get; private set; }

    /// <summary>The rows, top to bottom.</summary>
    public IReadOnlyList<KyRow> Rows => _rows;

    /// <summary>Same as the full overload; maxValue take their default values ("").</summary>
    public KySection Value(string label, string value)
    {
        ModLog.Verbose("KySection.Value: overload without maxValue (defaults used)");
        return Value(label, value, "");
    }

    /// <summary>
    ///     A label and its value; where the value changes with quality, maxValue is shown in a second column.
    /// </summary>
    public KySection Value(string label, string value, string maxValue)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KySection.Value(label={CoreLog.Shown(label)}, value={CoreLog.Shown(value)}, " +
                $"maxValue={CoreLog.Shown(maxValue)})");
        }

        _rows.Add(new KyValueRow(label, value, maxValue));
        {
            KySection valueResult = this;
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KySection.Value: returns {CoreLog.Shown(valueResult)} (line 27)");
            }

            return valueResult;
        }
    }

    /// <summary>
    ///     A small header over the value columns of the rows below (e.g. "Quality 1" | "Quality 4"). Use it before rows
    ///     that have a maxValue.
    /// </summary>
    public KySection Columns(string value, string maxValue)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KySection.Columns(value={CoreLog.Shown(value)}, maxValue={CoreLog.Shown(maxValue)})");
        }

        _rows.Add(new KyColumnsRow(value, maxValue));
        {
            KySection columnsResult = this;
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KySection.Columns: returns {CoreLog.Shown(columnsResult)} (line 35)");
            }

            return columnsResult;
        }
    }

    /// <summary>
    ///     A element the mod brings itself - meant for a 3D viewport (a model view cannot be described as rows).
    ///     KydlCore adds it, applies its text size to everything in it in the same call, and builds it again only when
    ///     the page State changes (so the view keeps its rotation while the State stays). Not for text: describe text
    ///     with the rows.
    /// </summary>
    public KySection Hosted(Func<VisualElement> build)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KySection.Hosted(build={CoreLog.Shown(build)})");
        }

        _rows.Add(new KyHostedRow(build));
        {
            KySection hosted = this;
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KySection.Hosted: returns {CoreLog.Shown(hosted)} (line 46)");
            }

            return hosted;
        }
    }

    /// <summary>A line of explaining text.</summary>
    public KySection Note(string text)
    {
        if (CoreLog.Due("KySection.Note", CoreLog.Brief))
        {
            ModLog.Every("KySection.Note", CoreLog.Brief, $"KySection.Note(text={CoreLog.Shown(text)})");
        }

        _rows.Add(new KyNoteRow(text));
        {
            KySection note = this;
            if (CoreLog.Due("KySection.Note:54", CoreLog.Brief))
            {
                ModLog.Every("KySection.Note:54", CoreLog.Brief,
                    $"KySection.Note: returns {CoreLog.Shown(note)} (line 54)");
            }

            return note;
        }
    }

    /// <summary>
    ///     A label and a drop-down of choices; `chosen` gets the id of the picked one (the page is built again right
    ///     after).
    /// </summary>
    public KySection Choice(string label, IList<KyChoice> choices, string selected, Action<string> chosen)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KySection.Choice(label={CoreLog.Shown(label)}, choices={CoreLog.Shown(choices)}, " +
                $"selected={CoreLog.Shown(selected)}, chosen={CoreLog.Shown(chosen)})");
        }

        _rows.Add(new KyChoiceRow(label, choices, selected, chosen));
        {
            KySection choice = this;
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KySection.Choice: returns {CoreLog.Shown(choice)} (line 62)");
            }

            return choice;
        }
    }

    /// <summary>
    ///     A table: a header line and one line per row, each cell a text, a button or a drop-down (see
    ///     <see cref="KyCell" />). Texts may change between builds without the State changing (they are updated in
    ///     place); the rows and cell kinds may not.
    /// </summary>
    public KySection Table(IList<string> headers, IList<KyCell[]> rows)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KySection.Table(headers={CoreLog.Shown(headers)}, rows={CoreLog.Shown(rows)})");
        }

        _rows.Add(new KyTableRow(headers, rows));
        {
            KySection tableResult = this;
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KySection.Table: returns {CoreLog.Shown(tableResult)} (line 70)");
            }

            return tableResult;
        }
    }

    /// <summary>
    ///     A switch with a label; `changed` gets the new state. The page is NOT rebuilt by the change (the switch shows
    ///     it); put what the switch changes into the page State.
    /// </summary>
    public KySection Toggle(string label, bool on, Action<bool> changed)
    {
        if (CoreLog.Due("KySection.Toggle", CoreLog.Brief))
        {
            ModLog.Every("KySection.Toggle", CoreLog.Brief,
                $"KySection.Toggle(label={CoreLog.Shown(label)}, on={CoreLog.Shown(on)}, " +
                $"changed={CoreLog.Shown(changed)})");
        }

        _rows.Add(new KyToggleRow(label, on, changed));
        {
            KySection toggle = this;
            if (CoreLog.Due("KySection.Toggle:78", CoreLog.Brief))
            {
                ModLog.Every("KySection.Toggle:78", CoreLog.Brief,
                    $"KySection.Toggle: returns {CoreLog.Shown(toggle)} (line 78)");
            }

            return toggle;
        }
    }

    /// <summary>
    ///     A slider with a label; `format` is the .NET number format of the shown value (e.g. "0.0"). `changed` is
    ///     called while it is dragged; the page is NOT rebuilt by it.
    /// </summary>
    public KySection Slider(string label, float min, float max, float value, string format, Action<float> changed)
    {
        if (CoreLog.Due("KySection.Slider", CoreLog.Brief))
        {
            ModLog.Every("KySection.Slider", CoreLog.Brief,
                $"KySection.Slider(label={CoreLog.Shown(label)}, min={CoreLog.Shown(min)}, max={CoreLog.Shown(max)}, " +
                $"value={CoreLog.Shown(value)}, format={CoreLog.Shown(format)}, changed={CoreLog.Shown(changed)})");
        }

        _rows.Add(new KySliderRow(label, min, max, value, format, changed));
        {
            KySection sliderResult = this;
            if (CoreLog.Due("KySection.Slider:86", CoreLog.Brief))
            {
                ModLog.Every("KySection.Slider:86", CoreLog.Brief,
                    $"KySection.Slider: returns {CoreLog.Shown(sliderResult)} (line 86)");
            }

            return sliderResult;
        }
    }

    /// <summary>A text box with a label; `changed` gets the new text. The page is NOT rebuilt by the change.</summary>
    public KySection TextBox(string label, string value, int maxLength, Action<string> changed)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KySection.TextBox(label={CoreLog.Shown(label)}, value={CoreLog.Shown(value)}, " +
                $"maxLength={CoreLog.Shown(maxLength)}, changed={CoreLog.Shown(changed)})");
        }

        _rows.Add(new KyTextRow(label, value, maxLength, changed));
        {
            KySection textBox = this;
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KySection.TextBox: returns {CoreLog.Shown(textBox)} (line 94)");
            }

            return textBox;
        }
    }

    /// <summary>A list of text lines (one bullet each); `title` is a small caption above it ("" = none).</summary>
    public KySection List(string title, IList<string> items)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KySection.List(title={CoreLog.Shown(title)}, items={CoreLog.Shown(items)})");
        }

        _rows.Add(new KyListRow(title, items));
        {
            KySection listResult = this;
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KySection.List: returns {CoreLog.Shown(listResult)} (line 102)");
            }

            return listResult;
        }
    }

    /// <summary>A button with a label.</summary>
    public KySection Button(string label, Action clicked)
    {
        if (CoreLog.Due("KySection.Button", CoreLog.Brief))
        {
            ModLog.Every("KySection.Button", CoreLog.Brief,
                $"KySection.Button(label={CoreLog.Shown(label)}, clicked={CoreLog.Shown(clicked)})");
        }

        _rows.Add(new KyButtonRow(label, clicked));
        {
            KySection buttonResult = this;
            if (CoreLog.Due("KySection.Button:110", CoreLog.Brief))
            {
                ModLog.Every("KySection.Button:110", CoreLog.Brief,
                    $"KySection.Button: returns {CoreLog.Shown(buttonResult)} (line 110)");
            }

            return buttonResult;
        }
    }
}
