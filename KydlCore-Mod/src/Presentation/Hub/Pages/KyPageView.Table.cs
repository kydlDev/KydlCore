// KyPageView.Table.cs - the ky page view table

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Ui;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

internal static partial class KyPageView
{
    private const float FirstColumnWidth = 170f;
    private const int MarginTop3 = 3;
    private const int MarginBottom3 = 3;
    private const float F100 = 100f;
    private const float Width180 = 180f;
    private const int MarginRight4 = 4;
    private const float Width90 = 90f;

    private static void AddTable(VisualElement host, KyTableRow table, Action rebuild, List<Label> live)
    {
        if (CoreLog.Due("KyPageView.AddTable", CoreLog.Brief))
        {
            ModLog.Every("KyPageView.AddTable", CoreLog.Brief,
                $"KyPageView.AddTable(host={CoreLog.Shown(host)}, table={CoreLog.Shown(table)}, " +
                $"rebuild={CoreLog.Shown(rebuild)}, live={CoreLog.Shown(live)})");
        }

        if (table.Headers.Count > 0)
        {
            VisualElement head = Line();
            for (int i = 0; i < table.Headers.Count; i++)
            {
                head.Add(Track(KyPageRows.Cell(table.Headers[i], ColWidth(i), UiKit.TextDim), live));
            }

            host.Add(head);
        }

        foreach (KyCell[] cells in table.Cells)
        {
            VisualElement line = Line();
            for (int i = 0; i < cells.Length; i++)
            {
                line.Add(CellElement(cells[i], i, rebuild, live));
            }

            host.Add(line);
        }
    }

    private static VisualElement Line()
    {
        if (CoreLog.Due("KyPageView.Line", CoreLog.Brief))
        {
            ModLog.Every("KyPageView.Line", CoreLog.Brief, "KyPageView.Line()");
        }

        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.Center;
        r.style.flexShrink = 0;
        r.style.marginTop = MarginTop3;
        r.style.marginBottom = MarginBottom3;
        {
            VisualElement lineResult = r;
            if (CoreLog.Due("KyPageView.Line:124", CoreLog.Brief))
            {
                ModLog.Every("KyPageView.Line:124", CoreLog.Brief,
                    $"KyPageView.Line: returns {CoreLog.Shown(lineResult)} (line 124)");
            }

            return lineResult;
        }
    }

    private static float ColWidth(int column)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPageView.ColWidth:353", CoreLog.Brief, "KyPageView.ColWidth returns");
        }

        return column == 0 ? FirstColumnWidth : F100;
    }

    private static Label Track(Label l, List<Label> live)
    {
        live.Add(l);

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPageView.Track:359", CoreLog.Brief, "KyPageView.Track returns");
        }

        return l;
    }

    private static VisualElement CellElement(KyCell c, int column, Action rebuild, List<Label> live)
    {
        if (CoreLog.Due("KyPageView.CellElement", CoreLog.Brief))
        {
            ModLog.Every("KyPageView.CellElement", CoreLog.Brief,
                $"KyPageView.CellElement(c={CoreLog.Shown(c)}, column={CoreLog.Shown(column)}, " +
                $"rebuild={CoreLog.Shown(rebuild)}, live={CoreLog.Shown(live)})");
        }

        if (c.Kind == KyCell.Kinds.Text)
        {
            {
                VisualElement textCell = TextCell(c, column, live);
                if (CoreLog.Due("KyPageView.CellElement:138", CoreLog.Brief))
                {
                    ModLog.Every("KyPageView.CellElement:138", CoreLog.Brief,
                        $"KyPageView.CellElement: returns {CoreLog.Shown(textCell)} (line 138)");
                }

                return textCell;
            }
        }

        if (c.Kind == KyCell.Kinds.Drop)
        {
            VisualElement drop = DropCell(c, rebuild);
            {
                VisualElement cellElement = drop;
                if (CoreLog.Due("KyPageView.CellElement:147", CoreLog.Brief))
                {
                    ModLog.Every("KyPageView.CellElement:147", CoreLog.Brief,
                        $"KyPageView.CellElement: returns {CoreLog.Shown(cellElement)} (line 147)");
                }

                return cellElement;
            }
        }

        VisualElement box = ButtonCell(c, rebuild);
        {
            VisualElement cellElementResult = box;
            if (CoreLog.Due("KyPageView.CellElement:167", CoreLog.Brief))
            {
                ModLog.Every("KyPageView.CellElement:167", CoreLog.Brief,
                    $"KyPageView.CellElement: returns {CoreLog.Shown(cellElementResult)} (line 167)");
            }

            return cellElementResult;
        }
    }

    private static VisualElement TextCell(KyCell c, int column, List<Label> live)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyPageView.TextCell(c={CoreLog.Shown(c)}, column={column})");
        }

        Label label = KyPageRows.Cell(c.Text, ColWidth(column), UiKit.Text);
        if (c.IsRich)
        {
            label.enableRichText = true;
        }

        Label tracked = Track(label, live);
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyPageView.TextCell: returns {CoreLog.Shown(tracked)}");
        }

        return tracked;
    }

    private static VisualElement DropCell(KyCell c, Action rebuild)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyPageView.DropCell(c={CoreLog.Shown(c)})");
        }

        var ids = new List<string>();
        var text = new Dictionary<string, string>();
        foreach (KyChoice ch in c.Choices)
        {
            ids.Add(ch.Id);
            text[ch.Id] = ch.Text;
        }

        string firstId = ids.Count > 0 ? ids[0] : "";
        string selected = ids.Contains(c.Selected) ? c.Selected : firstId;
        Button drop = UiControls.Dropdown(ids, selected, id =>
        {
            string t;

            if (CoreLog.IsOn())
            {
                ModLog.Every("KyPageView.DropCell:455", CoreLog.Brief, "KyPageView.DropCell returns");
            }

            return text.TryGetValue(id, out t) ? t : id;
        }, id =>
        {
            if (c.Chosen != null)
            {
                c.Chosen(id);
            }

            rebuild();
        });
        drop.style.width = Width180;
        drop.style.flexShrink = 0;
        drop.style.marginRight = MarginRight4;
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyPageView.DropCell: returns {CoreLog.Shown(drop)}");
        }

        return drop;
    }

    private static VisualElement ButtonCell(KyCell c, Action rebuild)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyPageView.ButtonCell(c={CoreLog.Shown(c)})");
        }

        var box = new VisualElement();
        box.style.flexDirection = FlexDirection.Row;
        box.style.alignItems = Align.Center;
        box.style.flexShrink = 0;
        Action normal = null;
        Action act = () =>
        {
            if (c.Clicked != null)
            {
                c.Clicked();
            }

            rebuild();
        };
        normal = () =>
        {
            box.Clear();
            box.Add(Sized(UiControls.Button(c.Text, c.ConfirmText.Length == 0
                ? act
                : (Action)(() =>
                {
                    box.Clear();
                    box.Add(KyPageRows.Cell(c.ConfirmText, -1f, UiKit.Text));
                    box.Add(Sized(UiControls.Button(c.YesText, act, true)));
                    box.Add(Sized(UiControls.Button(c.NoText, normal)));
                    ConfigPage.ScaleFonts(box);
                }))));
            ConfigPage.ScaleFonts(box);
        };
        normal();
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyPageView.ButtonCell: returns {CoreLog.Shown(box)}");
        }

        return box;
    }

    private static Button Sized(Button b)
    {
        b.style.width = Width90;
        b.style.flexShrink = 0;
        b.style.marginRight = MarginRight4;

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPageView.Sized:526", CoreLog.Brief, "KyPageView.Sized returns");
        }

        return b;
    }
}
