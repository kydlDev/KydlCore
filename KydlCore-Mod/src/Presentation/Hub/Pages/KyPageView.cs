// KyPageView.cs - T-098: the renderer of 

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Domain;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>
///     T-098: the renderer of <see cref="KyPage" />. Builds the elements with the kit's theme and scales the text to
///     the hub's page size in the SAME call, before the element is returned (so no frame ever shows the unscaled size),
///     and replaces the content only when the page's State changed.
/// </summary>
internal static partial class KyPageView
{
    private const string LogKyPageViewHost45 = "KyPageView.Host:45";
    private const string LogKyPageViewHostReturns = "KyPageView.Host returns";
    private const string LogKyPageViewHostReturnsLine35 = "KyPageView.Host: returns (line 35)";
    private const string LogKyPageViewUpdateTextsReturnsLine91 = "KyPageView.UpdateTexts: returns (line 91)";
    private const string LogKyPageViewUpdateTextsReturnsLine95 = "KyPageView.UpdateTexts: returns (line 95)";
    private const string LogKyPageViewChoiceLine664 = "KyPageView.ChoiceLine:664";
    private const string LogKyPageViewChoiceLineReturns = "KyPageView.ChoiceLine returns";

    private const float LabelWidth = 210f, ValueWidth = 140f;

    /// <summary>A host element showing what `build` returns, refreshed every `refreshMs`.</summary>
    internal static VisualElement Host(Func<KyPage> build, int refreshMs)
    {
        var host = new VisualElement { name = "kydl-page" };
        host.style.flexShrink = 0;
        string shown = null;
        List<Label> live = null;
        Action render = null;
        render = () =>
        {
            KyPage page;
            try
            {
                page = build();
            }
            catch (Exception e)
            {
                ModLog.Warn($"KyPageView: the page builder threw {e.GetType().Name}: {e.Message}");
                return;
            }

            if (page == null)
            {
                ModLog.Every(LogKyPageViewHost45, CoreLog.Brief, LogKyPageViewHostReturns);
                return;
            }

            if (!PageRules.NeedsRebuild(shown, page.State))
            {
                UpdateTexts(live, page);
                {
                    if (CoreLog.On)
                    {
                        ModLog.Verbose(LogKyPageViewHostReturnsLine35);
                    }

                    return;
                }
            }

            shown = page.State ?? "";
            host.Clear();
            live = new List<Label>();
            Fill(host, page, () =>
            {
                shown = null;
                render();
            }, live);
            ConfigPage.ScaleFonts(host);
        };
        render();
        IVisualElementScheduledItem tick = host.schedule.Execute(render).Every(Math.Max(250, refreshMs));
        host.RegisterCallback<DetachFromPanelEvent>(e => tick.Pause());
        host.RegisterCallback<AttachToPanelEvent>(e => tick.Resume());
        {
            VisualElement hostResult = host;
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyPageView.Host: returns {CoreLog.Shown(hostResult)} (line 46)");
            }

            return hostResult;
        }
    }

    private static void Fill(VisualElement host, KyPage page, Action rebuild, List<Label> live)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.Fill(page={CoreLog.Shown(page)})");
        }

        foreach (KySection s in page.Sections)
        {
            if (s.Title.Length > 0)
            {
                host.Add(UiControls.Heading(s.Title));
            }

            foreach (KyRow row in s.Rows)
            {
                AddRow(host, row, rebuild, live);
            }
        }
    }

    private static void AddRow(VisualElement host, KyRow row, Action rebuild, List<Label> live)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.AddRow(row={CoreLog.Shown(row)})");
        }

        switch (row)
        {
            case KyToggleRow tg:
                host.Add(UiControls.Toggle(tg.Label, tg.On, on =>
                {
                    if (tg.Changed != null)
                    {
                        tg.Changed(on);
                    }
                }));
                break;
            case KySliderRow sl:
                host.Add(UiControls.Row(sl.Label, UiControls.Slider(sl.Min, sl.Max, sl.Value, sl.Format, val =>
                {
                    if (sl.Changed != null)
                    {
                        sl.Changed(val);
                    }
                })));
                break;
            case KyTextRow tx:
                host.Add(UiControls.Row(tx.Label, UiControls.TextField(tx.Value, tx.MaxLength, val =>
                {
                    if (tx.Changed != null)
                    {
                        tx.Changed(val);
                    }
                })));
                break;
            case KyListRow li:
                AddList(host, li);
                break;
            case KyHostedRow h:
                AddHosted(host, h);
                break;
            case KyColumnsRow k:
                host.Add(ColumnsLine(k));
                break;
            case KyTableRow t:
                AddTable(host, t, rebuild, live);
                break;
            case KyValueRow v:
                host.Add(ValueLine(v));
                break;
            case KyNoteRow n:
                host.Add(UiControls.Note(n.Label));
                break;
            case KyChoiceRow c:
                host.Add(ChoiceLine(c, rebuild));
                break;
            case KyButtonRow b:
                host.Add(UiControls.Button(b.Label, () =>
                {
                    if (b.Clicked != null)
                    {
                        b.Clicked();
                    }

                    rebuild();
                }));
                break;
        }
    }

    private static void AddHosted(VisualElement host, KyHostedRow h)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.AddHosted(h={CoreLog.Shown(h)})");
        }

        VisualElement el = null;
        try
        {
            el = h.Build != null ? h.Build() : null;
        }
        catch (Exception e)
        {
            ModLog.Warn($"KyPageView: a hosted element threw {e.GetType().Name}: {e.Message}");
        }

        if (el != null)
        {
            host.Add(el);
        }
    }

    /// <summary>The text cells of a page, in the order Fill adds them (the order UpdateTexts walks).</summary>
    private static IEnumerable<string> TextsOf(KyPage page)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.TextsOf(page={CoreLog.Shown(page)})");
        }

        foreach (KySection s in page.Sections)
        {
            foreach (KyRow row in s.Rows)
            {
                var t = row as KyTableRow;
                if (t == null)
                {
                    continue;
                }

                foreach (string text in TableTexts(t))
                {
                    yield return text;
                }
            }
        }
    }

    private static IEnumerable<string> TableTexts(KyTableRow t)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.TableTexts(t={CoreLog.Shown(t)})");
        }

        foreach (string h in t.Headers)
        {
            yield return h;
        }

        foreach (IList<KyCell> r in t.Cells)
        {
            foreach (KyCell c in r)
            {
                if (c.Kind == KyCell.Kinds.Text)
                {
                    yield return c.Text;
                }
            }
        }
    }

    /// <summary>
    ///     Same State: only the texts may differ; set the ones that did (no rebuild, so nothing flickers and an open
    ///     confirmation stays).
    /// </summary>
    private static void UpdateTexts(List<Label> live, KyPage page)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPageView.UpdateTexts(live={CoreLog.Shown(live)}, page={CoreLog.Shown(page)})");
        }

        if (live == null)
        {
            if (CoreLog.On)
            {
                ModLog.Verbose(LogKyPageViewUpdateTextsReturnsLine91);
            }

            return;
        }

        int i = 0;
        foreach (string text in TextsOf(page))
        {
            if (i >= live.Count)
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogKyPageViewUpdateTextsReturnsLine95);
                }

                return;
            }

            if (live[i].text != text)
            {
                live[i].text = text;
            }

            i++;
        }
    }

    private static void AddList(VisualElement host, KyListRow list)
    {
        if (CoreLog.Due("KyPageView.AddList", CoreLog.Brief))
        {
            ModLog.Every("KyPageView.AddList", CoreLog.Brief,
                $"KyPageView.AddList(host={CoreLog.Shown(host)}, list={CoreLog.Shown(list)})");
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

    private static VisualElement ColumnsLine(KyColumnsRow row)
    {
        if (CoreLog.Due("KyPageView.ColumnsLine", CoreLog.Brief))
        {
            ModLog.Every("KyPageView.ColumnsLine", CoreLog.Brief, $"KyPageView.ColumnsLine(row={CoreLog.Shown(row)})");
        }

        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.FlexStart;
        r.style.flexShrink = 0;
        r.style.marginTop = 2;
        r.style.marginBottom = 2;
        r.Add(Cell("", LabelWidth, UiKit.TextDim));
        r.Add(Cell(row.Value, ValueWidth, UiKit.TextDim));
        r.Add(Cell(row.MaxValue, ValueWidth, UiKit.TextDim));
        {
            VisualElement columnsLine = r;
            if (CoreLog.Due("KyPageView.ColumnsLine:188", CoreLog.Brief))
            {
                ModLog.Every("KyPageView.ColumnsLine:188", CoreLog.Brief,
                    $"KyPageView.ColumnsLine: returns {CoreLog.Shown(columnsLine)} (line 188)");
            }

            return columnsLine;
        }
    }

    private static VisualElement ValueLine(KyValueRow row)
    {
        if (CoreLog.Due("KyPageView.ValueLine", CoreLog.Brief))
        {
            ModLog.Every("KyPageView.ValueLine", CoreLog.Brief, $"KyPageView.ValueLine(row={CoreLog.Shown(row)})");
        }

        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.FlexStart;
        r.style.flexShrink = 0;
        r.style.marginTop = 2;
        r.style.marginBottom = 2;
        bool max = row.MaxValue.Length > 0;
        r.Add(Cell(row.Label, LabelWidth, UiKit.TextDim));
        r.Add(Cell(row.Value, max ? ValueWidth : -1f, UiKit.Text));
        if (max)
        {
            r.Add(Cell(row.MaxValue, ValueWidth, UiKit.Gold));
        }

        {
            VisualElement valueLine = r;
            if (CoreLog.Due("KyPageView.ValueLine:201", CoreLog.Brief))
            {
                ModLog.Every("KyPageView.ValueLine:201", CoreLog.Brief,
                    $"KyPageView.ValueLine: returns {CoreLog.Shown(valueLine)} (line 201)");
            }

            return valueLine;
        }
    }

    private static Label Cell(string text, float width, Color color)
    {
        if (CoreLog.Due("KyPageView.Cell", CoreLog.Brief))
        {
            ModLog.Every("KyPageView.Cell", CoreLog.Brief,
                $"KyPageView.Cell(text={CoreLog.Shown(text)}, width={CoreLog.Shown(width)}, " +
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
            if (CoreLog.Due("KyPageView.Cell:211", CoreLog.Brief))
            {
                ModLog.Every("KyPageView.Cell:211", CoreLog.Brief,
                    $"KyPageView.Cell: returns {CoreLog.Shown(cell)} (line 211)");
            }

            return cell;
        }
    }

    private static VisualElement ChoiceLine(KyChoiceRow row, Action rebuild)
    {
        if (CoreLog.Due("KyPageView.ChoiceLine", CoreLog.Brief))
        {
            ModLog.Every("KyPageView.ChoiceLine", CoreLog.Brief,
                $"KyPageView.ChoiceLine(row={CoreLog.Shown(row)}, rebuild={CoreLog.Shown(rebuild)})");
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
            ModLog.Every(LogKyPageViewChoiceLine664, CoreLog.Brief, LogKyPageViewChoiceLineReturns);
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
            if (CoreLog.Due("KyPageView.ChoiceLine:222", CoreLog.Brief))
            {
                ModLog.Every("KyPageView.ChoiceLine:222", CoreLog.Brief,
                    $"KyPageView.ChoiceLine: returns {CoreLog.Shown(choiceLine)} (line 222)");
            }

            return choiceLine;
        }
    }
}
