// PadRules.cs - A direction of the gamepad's D-pad / left stick (D-176)

using System;
using System.Collections.Generic;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>A direction of the gamepad's D-pad / left stick (D-176).</summary>
internal enum PadDir
{
    Up,
    Down,
    Left,
    Right
}

/// <summary>
///     The screen rectangle of one control the gamepad can focus (x, y = top left, in panel pixels; y grows downwards).
/// </summary>
internal readonly struct PadBox : IEquatable<PadBox>
{
    private const float DivideBy2 = 2f;

    internal PadBox(float x, float y, float w, float h)
    {
        CoreLog.Every("PadRules.PadBox:22", CoreLog.Brief, "PadRules.PadBox");
        X = x;
        Y = y;
        W = w;
        H = h;
    }

    internal float X { get; }
    internal float Y { get; }
    internal float W { get; }
    internal float H { get; }
    internal float CenterX => X + W / DivideBy2;
    internal float CenterY => Y + H / DivideBy2;

    public override string ToString()
    {
        CoreLog.Every("PadRules.ToString:38", CoreLog.Brief, "PadRules.ToString returns");
        return $"({X:0},{Y:0} {W:0}x{H:0})";
    }

    /// <summary>Value equality (S3898).</summary>
    bool IEquatable<PadBox>.Equals(PadBox other)
    {
        return X.CompareTo(other.X) == 0 && Y.CompareTo(other.Y) == 0 && W.CompareTo(other.W) == 0 &&
               H.CompareTo(other.H) == 0;
    }

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadBox.Equals", CoreLog.Brief, "PadBox.Equals()");
        }

        bool result = obj is PadBox other && ((IEquatable<PadBox>)this).Equals(other);

        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadBox.Equals:returns", CoreLog.Brief,
                $"PadBox.Equals: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadBox.GetHashCode", CoreLog.Brief, "PadBox.GetHashCode()");
        }

        int result = unchecked((X.GetHashCode() * 397) ^ (Y.GetHashCode() * 397) ^ (W.GetHashCode() * 397) ^
                               H.GetHashCode());

        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadBox.GetHashCode:returns", CoreLog.Brief,
                $"PadBox.GetHashCode: returns {CoreLog.Shown(result)}");
        }

        return result;
    }
}

/// <summary>
///     D-176 (user 2026-11-28: the KY hub must be usable with a gamepad): the game-free decisions of the hub's gamepad
///     navigation, unit tested. Which control the D-pad moves to (the nearest one in that direction, controls that line
///     up count as nearer), where the focus starts, the next / previous tab or mod (wrapping), and the open combo
///     setting ("JoyLTrigger+JoyLBumper+JoyBack" = hold the first ones, press the last).
/// </summary>
internal static class PadRules
{
    /// <summary>
    ///     The default open / close combo: hold LT + LB and press Select / Back (the game blocks the map on it; LT + LB
    ///     + Start is its console).
    /// </summary>
    internal const string DefaultCombo = "JoyLTrigger+JoyLBumper+JoyBack";

    private const float
        Ahead = 1f; // a control must be at least this far (px) in the direction to count as "in that direction"

    private const float
        SideWeight = 2f; // sideways distance counts double: a control straight below beats a nearer one off to the side

    /// <summary>The control to start on: the top-most, then left-most one; -1 when there is none.</summary>
    internal static int First(IReadOnlyList<PadBox> boxes)
    {
        int best = -1;
        for (int i = 0; boxes != null && i < boxes.Count; i++)
        {
            if (best < 0 || boxes[i].Y < boxes[best].Y - Ahead ||
                (Math.Abs(boxes[i].Y - boxes[best].Y) <= Ahead && boxes[i].X < boxes[best].X))
            {
                best = i;
            }
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"PadRules.First: {(boxes == null ? 0 : boxes.Count)} control(s) -> {best}");
        }

        return best;
    }

    /// <summary>
    ///     The control the D-pad moves to from <paramref name="current" />: the nearest one whose centre lies in
    ///     <paramref name="dir" />; sideways distance counts double and is 0 for a control that overlaps the current
    ///     one sideways. No control in that direction = <paramref name="current" />. An invalid current =
    ///     <see cref="First" />.
    /// </summary>
    internal static int Next(IReadOnlyList<PadBox> boxes, int current, PadDir dir)
    {
        if (boxes == null || boxes.Count == 0)
        {
            if (CoreLog.IsOn())
            {
                CoreLog.Every("PadRules.Next:61", CoreLog.Brief,
                    $"PadRules.Next: returns -1 (line 61) - inputs (boxes={boxes}, current={current}, dir={dir})");
            }

            return -1;
        }

        if (current < 0 || current >= boxes.Count)
        {
            int nextResult = First(boxes);
            if (CoreLog.IsOn())
            {
                CoreLog.Every("PadRules.Next:62", CoreLog.Brief, $"PadRules.Next: returns {nextResult} (line 62)");
            }

            return nextResult;
        }

        PadBox from = boxes[current];
        int best = Best(boxes, current, dir, from);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(
                $"PadRules.Next: from {current} {from} {dir} -> " +
                $"{best}{(best == current ? " (nothing that way)" : $" {boxes[best]}")}");
        }

        return best;
    }

    private static int Best(IReadOnlyList<PadBox> boxes, int current, PadDir dir, PadBox from)
    {
        int best = current;
        float bestScore = float.MaxValue;
        for (int i = 0; i < boxes.Count; i++)
        {
            if (i == current)
            {
                continue;
            }

            float score = Score(from, boxes[i], dir);
            if (score < bestScore)
            {
                bestScore = score;
                best = i;
            }
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"PadRules.Best: returns {best} (current {current}, {dir})");
        }

        return best;
    }

    private static float AheadOf(PadBox from, PadBox to, PadDir dir)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadRules.AheadOf", CoreLog.Brief,
                $"PadRules.AheadOf(from={CoreLog.Shown(from)}, to={CoreLog.Shown(to)}, dir={CoreLog.Shown(dir)})");
        }

        float result = dir switch
        {
            PadDir.Down => to.CenterY - from.CenterY,
            PadDir.Up => from.CenterY - to.CenterY,
            PadDir.Right => to.CenterX - from.CenterX,
            _ => from.CenterX - to.CenterX
        };

        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadRules.AheadOf:returns", CoreLog.Brief,
                $"PadRules.AheadOf: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    private static bool Overlaps(PadBox from, PadBox to, bool vertical)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadRules.Overlaps", CoreLog.Brief,
                $"PadRules.Overlaps(from={CoreLog.Shown(from)}, to={CoreLog.Shown(to)}, " +
                $"vertical={CoreLog.Shown(vertical)})");
        }

        bool result = vertical
            ? to.X < from.X + from.W && from.X < to.X + to.W
            : to.Y < from.Y + from.H && from.Y < to.Y + to.H;

        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadRules.Overlaps:returns", CoreLog.Brief,
                $"PadRules.Overlaps: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    // the repeat step a held time has reached (-1 before the delay)
    private static int StepOf(float held, float delay, float interval)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadRules.StepOf", CoreLog.Brief,
                $"PadRules.StepOf(held={CoreLog.Shown(held)}, delay={CoreLog.Shown(delay)}, " +
                $"interval={CoreLog.Shown(interval)})");
        }

        int result = held < delay ? -1 : (int)Math.Floor((held - delay) / interval);

        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadRules.StepOf:returns", CoreLog.Brief,
                $"PadRules.StepOf: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    // float.MaxValue = not in that direction
    private static float Score(PadBox from, PadBox to, PadDir dir)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadRules.Score", CoreLog.Brief, $"PadRules.Score(from={from}, to={to}, dir={dir})");
        }

        bool vertical = dir == PadDir.Up || dir == PadDir.Down;
        float ahead = AheadOf(from, to, dir);
        if (ahead < Ahead)
        {
            const float maxValue = float.MaxValue;
            if (CoreLog.IsOn())
            {
                CoreLog.Every("PadRules.Score:88", CoreLog.Brief, $"PadRules.Score: returns {maxValue} (line 88)");
            }

            return maxValue;
        }

        bool overlaps = Overlaps(from, to, vertical);
        float centreGap = vertical ? to.CenterX - from.CenterX : to.CenterY - from.CenterY;
        float side = overlaps ? 0f : Math.Abs(centreGap);
        {
            float scoreResult = ahead + side * SideWeight;
            if (CoreLog.IsOn())
            {
                CoreLog.Every("PadRules.Score:91", CoreLog.Brief, $"PadRules.Score: returns {scoreResult} (line 91)");
            }

            return scoreResult;
        }
    }

    /// <summary>
    ///     The item <paramref name="step" /> places after <paramref name="current" /> in <paramref name="items" />,
    ///     wrapping around; the first item when current is not in the list; null for an empty list.
    /// </summary>
    internal static string Step(IReadOnlyList<string> items, string current, int step)
    {
        if (items == null || items.Count == 0)
        {
            if (CoreLog.IsOn())
            {
                CoreLog.Every("PadRules.Step:97", CoreLog.Brief,
                    $"PadRules.Step: returns null (line 97) - inputs (items={items}, current={current}, step={step})");
            }

            return null;
        }

        int at = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i], current, StringComparison.Ordinal))
            {
                at = i;
                break;
            }
        }

        string result = at < 0 ? items[0] : items[((at + step) % items.Count + items.Count) % items.Count];
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"PadRules.Step: '{current}' {step:+0;-0} of {items.Count} -> '{result}'");
        }

        return result;
    }

    /// <summary>
    ///     Reads a combo setting: game button names joined with '+'; the last one is pressed, the others are held.
    ///     False (and the default combo's parts) for an empty or one-button text; spaces are ignored.
    /// </summary>
    internal static bool TryParseCombo(string text, out string[] held, out string press)
    {
        var parts = new List<string>();
        foreach (string p in (text ?? "").Split('+'))
        {
            if (p.Trim().Length > 0)
            {
                parts.Add(p.Trim());
            }
        }

        bool ok = parts.Count >= 2;
        if (!ok)
        {
            parts.Clear();
            parts.AddRange(DefaultCombo.Split('+'));
        }

        press = parts[parts.Count - 1];
        parts.RemoveAt(parts.Count - 1);
        held = parts.ToArray();
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(
                $"PadRules.TryParseCombo('{text}'): {(ok ? "" : "not a combo, default used - ")}hold " +
                $"{string.Join("+", held)}, press {press}");
        }

        return ok;
    }

    /// <summary>
    ///     The held-direction repeat: the first press moves at once, holding moves again after
    ///     <paramref name="delay" /> s and then every <paramref name="interval" /> s. Gives whether a move fires now,
    ///     from how long the direction has been held this frame and the frame before.
    /// </summary>
    internal static bool RepeatFires(float heldBefore, float heldNow, float delay, float interval)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadRules.RepeatFires", CoreLog.Brief,
                $"PadRules.RepeatFires(heldBefore={heldBefore}, heldNow={heldNow}, delay={delay}, " +
                $"interval={interval})");
        }

        if (heldNow <= 0f)
        {
            bool repeatFires = heldNow > 0f;
            if (CoreLog.IsOn())
            {
                CoreLog.Every("PadRules.RepeatFires:129", CoreLog.Brief,
                    $"PadRules.RepeatFires: returns {repeatFires} (line 129)");
            }

            return repeatFires;
        }

        if (heldBefore <= 0f)
        {
            bool repeatFiresResult = heldNow > 0f;
            if (CoreLog.IsOn())
            {
                CoreLog.Every("PadRules.RepeatFires:130", CoreLog.Brief,
                    $"PadRules.RepeatFires: returns {repeatFiresResult} (line 130)");
            }

            return repeatFiresResult;
        }

        if (heldNow < delay || interval <= 0f)
        {
            bool repeatFiresValue = heldNow < 0f;
            if (CoreLog.IsOn())
            {
                CoreLog.Every("PadRules.RepeatFires:131", CoreLog.Brief,
                    $"PadRules.RepeatFires: returns {repeatFiresValue} (line 131)");
            }

            return repeatFiresValue;
        }

        {
            bool repeatFires2 = StepOf(heldNow, delay, interval) > StepOf(heldBefore, delay, interval);
            if (CoreLog.IsOn())
            {
                CoreLog.Every("PadRules.RepeatFires:134", CoreLog.Brief,
                    $"PadRules.RepeatFires: returns {repeatFires2} (line 134)");
            }

            return repeatFires2;
        }
    }
}
