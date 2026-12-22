// KyPageView.cs - T-098: the renderer of

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Domain;
using KydlCore.Ui;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>
///     T-098: the renderer of <see cref="KyPage" />. Builds the elements with the kit's theme and scales the text to
///     the hub's page size in the SAME call, before the element is returned (so no frame ever shows the unscaled size),
///     and replaces the content only when the page's State changed.
/// </summary>
internal static partial class KyPageView
{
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
                if (CoreLog.IsOn())
                {
                    ModLog.Every("KyPageView.Host:45", CoreLog.Brief, "KyPageView.Host returns");
                }

                return;
            }

            if (!PageRules.NeedsRebuild(shown, page.State))
            {
                UpdateTexts(live, page);
                {
                    if (CoreLog.IsOn())
                    {
                        ModLog.Verbose("KyPageView.Host: returns (line 35)");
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
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KyPageView.Host: returns {CoreLog.Shown(hostResult)} (line 46)");
            }

            return hostResult;
        }
    }

    private static void Fill(VisualElement host, KyPage page, Action rebuild, List<Label> live)
    {
        if (CoreLog.IsOn())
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
        if (CoreLog.IsOn())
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
                KyPageRows.AddList(host, li);
                break;
            case KyHostedRow h:
                AddHosted(host, h);
                break;
            case KyColumnsRow k:
                host.Add(KyPageRows.ColumnsLine(k));
                break;
            case KyTableRow t:
                AddTable(host, t, rebuild, live);
                break;
            case KyValueRow v:
                host.Add(KyPageRows.ValueLine(v));
                break;
            case KyNoteRow n:
                host.Add(UiControls.Note(n.Label));
                break;
            case KyChoiceRow c:
                host.Add(KyPageRows.ChoiceLine(c, rebuild));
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
            default:
                ModLog.Verbose($"KyPageView.AddRow: no view for {row?.GetType().Name ?? "null"} - skipped");
                break;
        }
    }

    private static void AddHosted(VisualElement host, KyHostedRow h)
    {
        if (CoreLog.IsOn())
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
        if (CoreLog.IsOn())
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
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyPageView.TableTexts(t={CoreLog.Shown(t)})");
        }

        foreach (string h in t.Headers)
        {
            yield return h;
        }

        foreach (KyCell[] r in t.Cells)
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
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyPageView.UpdateTexts(live={CoreLog.Shown(live)}, page={CoreLog.Shown(page)})");
        }

        if (live == null)
        {
            if (CoreLog.IsOn())
            {
                ModLog.Verbose("KyPageView.UpdateTexts: returns (line 91)");
            }

            return;
        }

        int i = 0;
        foreach (string text in TextsOf(page))
        {
            if (i >= live.Count)
            {
                if (CoreLog.IsOn())
                {
                    ModLog.Verbose("KyPageView.UpdateTexts: returns (line 95)");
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
}
