// EyeIcon.cs - the eye beside a webhook box, drawn as lines (sharp at every size, no picture file)

using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>
///     An open eye, or the eye crossed out (user 2026-12-23: the address is hidden). All sizes are shares of the icon's
///     side.
/// </summary>
internal sealed class EyeIcon : VisualElement
{
    private const float LidRadius = 0.496f;
    private const float LidOffset = 0.257f;
    private const float LidEndDegrees = 31.2f;
    private const float HalfTurn = 180f;
    private const float FullTurn = 360f;
    private const float LineShare = 0.062f;
    private const float PupilRadius = 0.135f;
    private const float GlintRadius = 0.042f;
    private const float SlashFrom = 0.17f;
    private const float SlashGapShare = 0.17f;
    private static readonly Vector2 Glint = new(0.047f, -0.054f);

    private bool _crossed;

    internal EyeIcon()
    {
        generateVisualContent += Draw;
        ModLog.Verbose($"EyeIcon.EyeIcon: crossed out {_crossed}");
    }

    /// <summary>True: crossed out, the address is hidden.</summary>
    internal bool Crossed
    {
        get => _crossed;
        set
        {
            _crossed = value;
            MarkDirtyRepaint();
        }
    }

    private void Draw(MeshGenerationContext context)
    {
        float side = Mathf.Min(contentRect.width, contentRect.height);
        Vector2 centre = contentRect.center;
        Painter2D pen = context.painter2D;
        pen.lineCap = LineCap.Round;
        pen.lineJoin = LineJoin.Round;
        DrawEye(pen, centre, side);
        if (_crossed)
        {
            // first a wider line in the page's colour: a gap between the eye and the slash
            DrawSlash(pen, centre, side, UiKit.Panel, SlashGapShare);
            DrawSlash(pen, centre, side, UiKit.ValueColor, LineShare);
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"EyeIcon.Draw: {side:0} px, crossed out {_crossed}");
        }
    }

    private static void DrawEye(Painter2D pen, Vector2 centre, float side)
    {
        Vector2 down = Vector2.up * (LidOffset * side); // y grows downwards on a page
        pen.strokeColor = UiKit.ValueColor;
        pen.fillColor = UiKit.ValueColor;
        pen.lineWidth = LineShare * side;
        pen.BeginPath();
        pen.Arc(centre + down, LidRadius * side, Angle.Degrees(HalfTurn + LidEndDegrees),
            Angle.Degrees(FullTurn - LidEndDegrees));
        pen.Arc(centre - down, LidRadius * side, Angle.Degrees(LidEndDegrees),
            Angle.Degrees(HalfTurn - LidEndDegrees));
        pen.ClosePath();
        pen.Stroke();

        // the glint is a hole in the pupil
        Vector2 glint = centre + Glint * side;
        pen.BeginPath();
        pen.Arc(centre, PupilRadius * side, Angle.Degrees(0f), Angle.Degrees(FullTurn));
        pen.ClosePath();
        pen.MoveTo(glint + Vector2.right * (GlintRadius * side));
        pen.Arc(glint, GlintRadius * side, Angle.Degrees(0f), Angle.Degrees(FullTurn));
        pen.ClosePath();
        pen.Fill(FillRule.OddEven);
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"EyeIcon.DrawEye: {side:0} px at {centre:0}");
        }
    }

    private static void DrawSlash(Painter2D pen, Vector2 centre, float side, Color colour, float share)
    {
        float half = (0.5f - SlashFrom) * side;
        pen.strokeColor = colour;
        pen.lineWidth = share * side;
        pen.BeginPath();
        pen.MoveTo(centre + new Vector2(-half, half));
        pen.LineTo(centre + new Vector2(half, -half));
        pen.Stroke();
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"EyeIcon.DrawSlash: {pen.lineWidth:0.0} px wide");
        }
    }
}
