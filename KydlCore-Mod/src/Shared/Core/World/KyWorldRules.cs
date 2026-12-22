// KyWorldRules.cs - pure part of KyTrade / KyDrops: names and number ranges.

using System;

namespace KydlCore.Core;

/// <summary>The pure part of KyTrade and KyDrops (unit-tested).</summary>
public static class KyWorldRules
{
    /// <summary>
    ///     Which <see cref="KyTrader" /> a trader prefab is ("Haldor", "Hildir", "BogWitch"; "(Clone)" ignored).
    ///     Expected outcome: that trader, <see cref="KyTrader.None" /> for any other name.
    /// </summary>
    public static KyTrader TraderOf(string prefabName)
    {
        string name = (prefabName ?? "").Replace("(Clone)", "").Trim();
        KyTrader trader;
        switch (name)
        {
            case "Haldor":
                trader = KyTrader.Haldor;
                break;
            case "Hildir":
                trader = KyTrader.Hildir;
                break;
            case "BogWitch":
                trader = KyTrader.BogWitch;
                break;
            default:
                trader = KyTrader.None;
                break;
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyWorldRules.TraderOf: '{prefabName}' -> {trader}");
        }

        return trader;
    }

    /// <summary>
    ///     A drop chance as the game wants it: a share between 0 and 1. Expected outcome: the value cut to that range.
    /// </summary>
    public static float Chance(float chance)
    {
        float cut = Math.Max(0f, Math.Min(1f, chance));
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyWorldRules.Chance: {chance} -> {cut}");
        }

        return cut;
    }

    /// <summary>
    ///     A drop's highest amount: never below its lowest. Expected outcome: <paramref name="max" /> or
    ///     <paramref name="min" />.
    /// </summary>
    public static int MaxAmount(int min, int max)
    {
        int result = max < min ? min : max;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyWorldRules.MaxAmount: min {min} max {max} -> {result}");
        }

        return result;
    }
}
