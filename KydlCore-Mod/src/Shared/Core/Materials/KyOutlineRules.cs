// KyOutlineRules.cs - pure part of KyOutline: which renderers get an outline and how wide the stencil wipe is.

using System;

namespace KydlCore.Core;

/// <summary>The pure part of KyOutline (unit-tested).</summary>
public static class KyOutlineRules
{
    /// <summary>The name prefix of the renderers KyOutline adds; they never get an outline themselves.</summary>
    public static string ClonePrefix { get; } = "Ky_Outline";

    /// <summary>
    ///     Expected outcome: true for a renderer that is part of the body: a skinned or plain mesh, not shadow-only,
    ///     not one of the outline's own clones.
    /// </summary>
    public static bool IsBodyRenderer(bool isMesh, bool shadowsOnly, string rendererName)
    {
        bool body = isMesh && !shadowsOnly &&
                    !(rendererName ?? "").StartsWith(ClonePrefix, StringComparison.Ordinal);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyOutlineRules.IsBodyRenderer: mesh={isMesh} shadowsOnly={shadowsOnly} " +
                            $"name='{rendererName}' -> {body}");
        }

        return body;
    }

    /// <summary>
    ///     Expected outcome: true when both lists hold the same items in the same order (two nulls are the same, one
    ///     null is not).
    /// </summary>
    public static bool SameItems<T>(T[] a, T[] b)
    {
        bool comparable = a != null && b != null && a.Length == b.Length;
        bool same = ReferenceEquals(a, b) || (comparable && FirstDifference(a, b) < 0);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyOutlineRules.SameItems: {a?.Length.ToString() ?? "null"} / " +
                            $"{b?.Length.ToString() ?? "null"} -> {same}");
        }

        return same;
    }

    /// <summary>
    ///     Two lists of the same length. Expected outcome: the first index that differs, -1 when none does.
    /// </summary>
    private static int FirstDifference<T>(T[] a, T[] b)
    {
        int at = -1;
        for (int i = 0; i < a.Length && at < 0; i++)
        {
            at = Equals(a[i], b[i]) ? -1 : i;
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyOutlineRules.FirstDifference: returns {at} of {a.Length}");
        }

        return at;
    }

    /// <summary>
    ///     The width of the stencil wipe: the ring's width plus 2 px, so the wipe covers the ring of a neighbour.
    ///     Expected outcome: width + 2 (0 + 2 for a negative width).
    /// </summary>
    public static float ClearWidth(float width)
    {
        float clear = Math.Max(0f, width) + 2f;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyOutlineRules.ClearWidth: width={width} -> {clear}");
        }

        return clear;
    }
}
