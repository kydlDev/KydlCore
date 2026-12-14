// TabRows.cs - One wrapping row of hub tabs (PLAN T-035, D-027): the tabs wrap onto lines; up to 2 lines are shown

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Ui;

/// <summary>
///     One wrapping row of hub tabs (PLAN T-035, D-027): the tabs wrap onto lines; up to 2 lines are shown. With more,
///     a thin scroll bar and two small arrows (the number of the top line between them) appear on the right and the
///     mouse wheel moves one line; a selected tab on a hidden line is brought into view. The lines and positions are
///     decided by the pure <see cref="TabPaging" />; this class measures the tabs (UI Toolkit lays them out first) and
///     moves the content. Compiled into the mod and shown by the Unity preview.
/// </summary>
internal sealed class TabRows
{
    private const int MarginTop2 = 2;
    private const float ViewHeight4 = 4f;
    private const float Percent100 = 100f;
    private const float W2 = 2f;
    private const int B4 = 4;

    private const string Log1 = "1";

    private const float RowTolerance = 6f; // tabs on one line differ by the lift of the selected one (3 px)
    private const float BarW = 4f, PagerW = 28f, Gap = 6f, Square = 26f;
    private readonly VisualElement _bar = new() { name = "kydl-tabrows-bar" };
    private readonly VisualElement _content = new() { name = "kydl-tabrows-content" };
    private readonly Label _number;
    private readonly VisualElement _pager = new() { name = "kydl-tabrows-pager" };
    private readonly List<VisualElement> _tabs = new();
    private readonly VisualElement _thumb = new() { name = "kydl-tabrows-thumb" };

    private readonly VisualElement _view = new() { name = "kydl-tabrows-view" };
    private bool _revealPending;
    private int _selected = -1;

    internal TabRows(string name)
    {
        Root = new VisualElement { name = name };
        Root.style.flexDirection = FlexDirection.Row;
        Root.style.flexShrink = 0;
        Root.style.alignItems = Align.FlexStart;

        _view.style.flexGrow = 1;
        _view.style.flexShrink = 1;
        _view.style.overflow = Overflow.Hidden;
        _content.style.flexDirection = FlexDirection.Row;
        _content.style.flexWrap = Wrap.Wrap;
        _content.style.alignItems = Align.FlexStart;
        // else the content shrinks to the (smaller) view on the last page, its height is wrong and the page is blank
        // (D-062)
        _content.style.flexShrink = 0;
        _view.Add(_content);

        _bar.style.width = BarW;
        _bar.style.marginLeft = Gap;
        _bar.style.marginTop = MarginTop2;
        _bar.style.display = DisplayStyle.None;
        _bar.style.flexShrink = 0;
        UiKit.Radius(_bar, MarginTop2);
        _bar.style.backgroundColor = UiKit.Track;
        _thumb.style.position = Position.Absolute;
        _thumb.style.left = 0;
        _thumb.style.right = 0;
        UiKit.Radius(_thumb, MarginTop2);
        _thumb.style.backgroundColor = UiKit.GoldDim;
        _bar.Add(_thumb);

        _pager.style.width = PagerW;
        _pager.style.marginLeft = Gap;
        _pager.style.alignItems = Align.Center;
        _pager.style.display = DisplayStyle.None;
        _pager.style.flexShrink = 0;
        _number = UiKit.Label(Log1, UiKit.SmallSize, UiKit.TextDim);
        _number.style.unityTextAlign = TextAnchor.MiddleCenter;
        _pager.Add(Arrow(-1));
        _pager.Add(_number);
        _pager.Add(Arrow(1));

        Root.Add(_view);
        Root.Add(_bar);
        Root.Add(_pager);
        _content.RegisterCallback<GeometryChangedEvent>(e => Reflow());
        Root.RegisterCallback<WheelEvent>(OnWheel);
    }

    /// <summary>The element to put into the hub window.</summary>
    internal VisualElement Root { get; }

    /// <summary>The line shown first (0-based).</summary>
    internal int Top { get; private set; }

    /// <summary>How many lines the tabs fill (known after the first layout).</summary>
    internal int Rows { get; private set; }

    /// <summary>Removes every tab; the next Add starts a new set.</summary>
    internal void Clear()
    {
        _content.Clear();
        _tabs.Clear();
        _selected = -1;
    }

    /// <summary>Adds a tab at the end; the selected one is brought into view once the lines are known.</summary>
    internal void Add(VisualElement tab, bool selected)
    {
        if (selected)
        {
            _selected = _tabs.Count;
            _revealPending = true;
        }

        _tabs.Add(tab);
        _content.Add(tab);
    }

    // Called by UI Toolkit when the tabs were laid out (and again when they change).
    private void Reflow()
    {
        var tops = _tabs.Select(t => t.layout.y).Where(y => !float.IsNaN(y)).ToList();
        if (tops.Count != _tabs.Count || tops.Count == 0)
        {
            SetRows(0);
            return;
        }

        float[] rowTops = TabPaging.RowTops(tops, RowTolerance);
        SetRows(rowTops.Length);
        if (_revealPending && _selected >= 0)
        {
            _revealPending = false;
            Top = TabPaging.Reveal(TabPaging.RowOf(tops, RowTolerance, _selected), Top, Rows);
        }

        Top = TabPaging.Clamp(Top, Rows);
        bool paging = TabPaging.Needed(Rows);
        float height = paging ? TabPaging.ViewHeight(rowTops, _content.layout.height, Top) : -1f;
        _content.style.translate = new Translate(0f, -TabPaging.Offset(rowTops, Top));
        ShowPaging(paging, height);
    }

    private void SetRows(int rows)
    {
        Rows = rows;
        if (!TabPaging.Needed(rows))
        {
            ShowPaging(false, -1f);
        }
    }

    private void ShowPaging(bool on, float viewHeight)
    {
        _view.style.height = on ? new StyleLength(viewHeight) : new StyleLength(StyleKeyword.Auto);
        _bar.style.display = _pager.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        if (!on)
        {
            Top = 0;
            return;
        }

        _bar.style.height = viewHeight - ViewHeight4;
        _thumb.style.top = Length.Percent(Percent100 * TabPaging.ThumbStart(Rows, Top));
        _thumb.style.height = Length.Percent(Percent100 * TabPaging.ThumbLength(Rows));
        _number.text = (Top + 1).ToString();
    }

    private void Move(int delta)
    {
        int next = TabPaging.Step(Top, delta, Rows);
        if (next == Top)
        {
            return;
        }

        Top = next;
        Reflow();
        UiLog.Verbose("TabRows: top line " + Top + " of " + Rows);
    }

    private void OnWheel(WheelEvent e)
    {
        if (!TabPaging.Needed(Rows))
        {
            return;
        }

        Move(e.delta.y > 0f ? 1 : -1);
        e.StopPropagation();
    }

    private static void DrawTriangle(MeshGenerationContext ctx, Rect r, bool up)
    {
        if (r.width < 1f || r.height < 1f)
        {
            return;
        }

        const float w = 12f;
        const float h = 8f;
        float cx = r.width * 0.5f;
        float cy = r.height * 0.5f;
        Painter2D p = ctx.painter2D;
        p.fillColor = UiKit.Gold;
        p.BeginPath();
        if (up)
        {
            p.MoveTo(new Vector2(cx - w / W2, cy + h / W2));
            p.LineTo(new Vector2(cx + w / W2, cy + h / W2));
            p.LineTo(new Vector2(cx, cy - h / W2));
        }
        else
        {
            p.MoveTo(new Vector2(cx - w / W2, cy - h / W2));
            p.LineTo(new Vector2(cx + w / W2, cy - h / W2));
            p.LineTo(new Vector2(cx, cy + h / W2));
        }

        p.ClosePath();
        p.Fill();
    }

    private VisualElement Arrow(int delta)
    {
        var b = new Button(() => Move(delta));
        b.style.fontSize = UiKit.SmallSize;
        b.style.color = UiKit.Gold;
        b.style.backgroundColor = Color.clear;
        b.style.flexShrink = 0;
        b.style.marginLeft = 0;
        b.style.marginRight = 0;
        b.style.marginTop = 0;
        b.style.marginBottom = 0;
        b.style.width = Square;
        b.style.height = Square; // a square, the glyph exactly in its middle
        b.style.justifyContent = Justify.Center;
        b.style.alignItems = Align.Center;
        // a drawn triangle: exactly in the middle, whatever the font does
        var tri = new VisualElement();
        tri.pickingMode = PickingMode.Ignore;
        tri.style.position = Position.Absolute;
        tri.style.left = 0;
        tri.style.right = 0;
        tri.style.top = 0;
        tri.style.bottom = 0;
        tri.generateVisualContent += ctx => DrawTriangle(ctx, tri.contentRect, delta < 0);
        b.Add(tri);
        UiKit.Pad(b, 0, 0);
        UiKit.Radius(b, B4);
        UiKit.Borders(b, 1, UiKit.Border);
        b.RegisterCallback<PointerEnterEvent>(e =>
        {
            UiKit.Borders(b, 1, UiKit.TabColor);
            b.style.backgroundColor = UiKit.PanelHover;
        });
        b.RegisterCallback<PointerLeaveEvent>(e =>
        {
            UiKit.Borders(b, 1, UiKit.Border);
            b.style.backgroundColor = Color.clear;
        });
        return b;
    }
}
