// KyPageView.Table.cs - the ky page view  table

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
    private const string LogKyPageViewLine = "KyPageView.Line";
    private const string LogKyPageViewLine2 = "KyPageView.Line()";
    private const string LogKyPageViewColWidth353 = "KyPageView.ColWidth:353";
    private const string LogKyPageViewColWidthReturns = "KyPageView.ColWidth returns";
    private const string LogKyPageViewTrack359 = "KyPageView.Track:359";
    private const string LogKyPageViewTrackReturns = "KyPageView.Track returns";
    private const string LogKyPageViewDropCell455 = "KyPageView.DropCell:455";
    private const string LogKyPageViewDropCellReturns = "KyPageView.DropCell returns";
    private const string LogKyPageViewSized526 = "KyPageView.Sized:526";
    private const string LogKyPageViewSizedReturns = "KyPageView.Sized returns";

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
                head.Add(Track(Cell(table.Headers[i], ColWidth(i), UiKit.TextDim), live));
            }

            host.Add(head);
        }

        foreach (IList<KyCell> cells in table.Cells)
        {
            VisualElement line = Line();
            for (int i = 0; i < cells.Count; i++)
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
            ModLog.Every(LogKyPageViewLine, CoreLog.Brief, LogKyPageViewLine2);
        }

        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.Center;
        r.style.flexShrink = 0;
        r.style.marginTop = 3;
        r.style.marginBottom = 3;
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
        ModLog.Every(LogKyPageViewColWidth353, CoreLog.Brief, LogKyPageViewColWidthReturns);
        return column == 0 ? 170f : 100f;
    }

    private static Label Track(Label l, List<Label> live)
    {
        live.Add(l);
        ModLog.Every(LogKyPageViewTrack359, CoreLog.Brief, LogKyPageViewTrackReturns);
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
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.TextCell(c={CoreLog.Shown(c)}, column={column})");
        }

        Label label = Cell(c.Text, ColWidth(column), UiKit.Text);
        if (c.IsRich)
        {
            label.enableRichText = true;
        }

        Label tracked = Track(label, live);
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.TextCell: returns {CoreLog.Shown(tracked)}");
        }

        return tracked;
    }

    private static VisualElement DropCell(KyCell c, Action rebuild)
    {
        if (CoreLog.On)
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
            ModLog.Every(LogKyPageViewDropCell455, CoreLog.Brief, LogKyPageViewDropCellReturns);
            return text.TryGetValue(id, out t) ? t : id;
        }, id =>
        {
            if (c.Chosen != null)
            {
                c.Chosen(id);
            }

            rebuild();
        });
        drop.style.width = 180f;
        drop.style.flexShrink = 0;
        drop.style.marginRight = 4;
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.DropCell: returns {CoreLog.Shown(drop)}");
        }

        return drop;
    }

    private static VisualElement ButtonCell(KyCell c, Action rebuild)
    {
        if (CoreLog.On)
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
                    box.Add(Cell(c.ConfirmText, -1f, UiKit.Text));
                    box.Add(Sized(UiControls.Button(c.YesText, act, true)));
                    box.Add(Sized(UiControls.Button(c.NoText, normal)));
                    ConfigPage.ScaleFonts(box);
                }))));
            ConfigPage.ScaleFonts(box);
        };
        normal();
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.ButtonCell: returns {CoreLog.Shown(box)}");
        }

        return box;
    }

    private static Button Sized(Button b)
    {
        b.style.width = 90f;
        b.style.flexShrink = 0;
        b.style.marginRight = 4;
        ModLog.Every(LogKyPageViewSized526, CoreLog.Brief, LogKyPageViewSizedReturns);
        return b;
    }
}
