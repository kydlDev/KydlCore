// KyPageRows.cs - the single-line row builders of a KyPage (split from KyPageView)

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>The list, columns, value, choice and plain text lines of a KyPage.</summary>
internal static class KyPageRows
{
    private const int MarginTop2 = 2;
    private const int MarginBottom2 = 2;
    private const float LabelWidth = 210f;
    private const float ValueWidth = 140f;

    internal static void AddList(VisualElement host, KyListRow list)
    {
        if (CoreLog.Due("KyPageRows.AddList", CoreLog.Brief))
        {
            ModLog.Every("KyPageRows.AddList", CoreLog.Brief,
                $"KyPageRows.AddList(host={CoreLog.Shown(host)}, list={CoreLog.Shown(list)})");
        }

        if (list.Label.Length > 0)
        {
            host.Add(Cell(list.Label, -1f, UiKit.TextDim));
        }

        foreach (string item in list.Items)
        {
            host.Add(Cell($"\u2022 {item}", -1f, UiKit.Text));
        }
    }

    internal static VisualElement ColumnsLine(KyColumnsRow row)
    {
        if (CoreLog.Due("KyPageRows.ColumnsLine", CoreLog.Brief))
        {
            ModLog.Every("KyPageRows.ColumnsLine", CoreLog.Brief, $"KyPageRows.ColumnsLine(row={CoreLog.Shown(row)})");
        }

        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.FlexStart;
        r.style.flexShrink = 0;
        r.style.marginTop = MarginTop2;
        r.style.marginBottom = MarginBottom2;
        r.Add(Cell(string.Empty, LabelWidth, UiKit.TextDim));
        r.Add(Cell(row.Value, ValueWidth, UiKit.TextDim));
        r.Add(Cell(row.MaxValue, ValueWidth, UiKit.TextDim));
        {
            VisualElement columnsLine = r;
            if (CoreLog.Due("KyPageRows.ColumnsLine:188", CoreLog.Brief))
            {
                ModLog.Every("KyPageRows.ColumnsLine:188", CoreLog.Brief,
                    $"KyPageRows.ColumnsLine: returns {CoreLog.Shown(columnsLine)} (line 188)");
            }

            return columnsLine;
        }
    }

    internal static VisualElement ValueLine(KyValueRow row)
    {
        if (CoreLog.Due("KyPageRows.ValueLine", CoreLog.Brief))
        {
            ModLog.Every("KyPageRows.ValueLine", CoreLog.Brief, $"KyPageRows.ValueLine(row={CoreLog.Shown(row)})");
        }

        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.FlexStart;
        r.style.flexShrink = 0;
        r.style.marginTop = MarginTop2;
        r.style.marginBottom = MarginBottom2;
        bool max = row.MaxValue.Length > 0;
        r.Add(Cell(row.Label, LabelWidth, UiKit.TextDim));
        r.Add(Cell(row.Value, max ? ValueWidth : -1f, UiKit.Text));
        if (max)
        {
            r.Add(Cell(row.MaxValue, ValueWidth, UiKit.Gold));
        }

        {
            VisualElement valueLine = r;
            if (CoreLog.Due("KyPageRows.ValueLine:201", CoreLog.Brief))
            {
                ModLog.Every("KyPageRows.ValueLine:201", CoreLog.Brief,
                    $"KyPageRows.ValueLine: returns {CoreLog.Shown(valueLine)} (line 201)");
            }

            return valueLine;
        }
    }

    internal static Label Cell(string text, float width, Color color)
    {
        if (CoreLog.Due("KyPageRows.Cell", CoreLog.Brief))
        {
            ModLog.Every("KyPageRows.Cell", CoreLog.Brief,
                $"KyPageRows.Cell(text={CoreLog.Shown(text)}, width={CoreLog.Shown(width)}, " +
                $"color={CoreLog.Shown(color)})");
        }

        Label l = UiKit.Label(text, UiKit.FontSize, color);
        l.style.whiteSpace = WhiteSpace.Normal;
        if (width >= 0f)
        {
            l.style.width = width;
            l.style.flexShrink = 0;
        }
        else
        {
            l.style.flexGrow = 1;
            l.style.flexShrink = 1;
        }

        {
            Label cell = l;
            if (CoreLog.Due("KyPageRows.Cell:211", CoreLog.Brief))
            {
                ModLog.Every("KyPageRows.Cell:211", CoreLog.Brief,
                    $"KyPageRows.Cell: returns {CoreLog.Shown(cell)} (line 211)");
            }

            return cell;
        }
    }

    internal static VisualElement ChoiceLine(KyChoiceRow row, Action rebuild)
    {
        if (CoreLog.Due("KyPageRows.ChoiceLine", CoreLog.Brief))
        {
            ModLog.Every("KyPageRows.ChoiceLine", CoreLog.Brief,
                $"KyPageRows.ChoiceLine(row={CoreLog.Shown(row)}, rebuild={CoreLog.Shown(rebuild)})");
        }

        var ids = new List<string>();
        var text = new Dictionary<string, string>();
        foreach (KyChoice ch in row.Choices)
        {
            ids.Add(ch.Id);
            text[ch.Id] = ch.Text;
        }

        string firstId = ids.Count > 0 ? ids[0] : "";
        string selected = ids.Contains(row.Selected) ? row.Selected : firstId;
        Button drop = UiControls.Dropdown(ids, selected, id =>
        {
            string t;

            if (CoreLog.IsOn())
            {
                ModLog.Every("KyPageRows.ChoiceLine:664", CoreLog.Brief, "KyPageRows.ChoiceLine returns");
            }

            return text.TryGetValue(id, out t) ? t : id;
        }, id =>
        {
            if (row.Chosen != null)
            {
                row.Chosen(id);
            }

            rebuild();
        });
        {
            VisualElement choiceLine = UiControls.Row(row.Label, drop);
            if (CoreLog.Due("KyPageRows.ChoiceLine:222", CoreLog.Brief))
            {
                ModLog.Every("KyPageRows.ChoiceLine:222", CoreLog.Brief,
                    $"KyPageRows.ChoiceLine: returns {CoreLog.Shown(choiceLine)} (line 222)");
            }

            return choiceLine;
        }
    }
}
