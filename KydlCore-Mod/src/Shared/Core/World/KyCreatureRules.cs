// KyCreatureRules.cs - pure part of KyCreatures: when and where a creature may spawn, and a list of names.

using System;
using System.Collections.Generic;

namespace KydlCore.Core;

/// <summary>At what time of day a creature spawns.</summary>
public enum KySpawnTime
{
    /// Day and night.
    Always,

    /// Only by day.
    Day,

    /// Only by night.
    Night
}

/// <summary>Whether a creature spawns in forest.</summary>
public enum KyForest
{
    /// In and outside forest.
    Both,

    /// Only in forest.
    Yes,

    /// Only outside forest.
    No
}

/// <summary>The pure part of KyCreatures (unit-tested).</summary>
public static class KyCreatureRules
{
    /// <summary>Expected outcome: the spawn at day / at night flags of <paramref name="time" />.</summary>
    public static (bool AtDay, bool AtNight) TimeFlags(KySpawnTime time)
    {
        bool atDay = time != KySpawnTime.Night;
        bool atNight = time != KySpawnTime.Day;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyCreatureRules.TimeFlags: {time} -> day {atDay}, night {atNight}");
        }

        return (atDay, atNight);
    }

    /// <summary>Expected outcome: the in forest / outside forest flags of <paramref name="forest" />.</summary>
    public static (bool InForest, bool OutsideForest) ForestFlags(KyForest forest)
    {
        bool inForest = forest != KyForest.No;
        bool outsideForest = forest != KyForest.Yes;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyCreatureRules.ForestFlags: {forest} -> in {inForest}, outside {outsideForest}");
        }

        return (inForest, outsideForest);
    }

    /// <summary>
    ///     The highest star level: 3 when the creature may have stars (the game counts the creature itself as level 1).
    ///     Expected outcome: 3 or 1.
    /// </summary>
    public static int MaxLevel(bool canHaveStars)
    {
        int level = canHaveStars ? 3 : 1;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyCreatureRules.MaxLevel: stars {canHaveStars} -> {level}");
        }

        return level;
    }

    /// <summary>
    ///     The names of a comma separated list, trimmed, empty ones left out. Expected outcome: the names (empty list
    ///     for null).
    /// </summary>
    public static IList<string> Names(string commaList)
    {
        var names = new List<string>();
        foreach (string part in (commaList ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string name = part.Trim();
            if (name.Length > 0)
            {
                names.Add(name);
            }
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyCreatureRules.Names: '{commaList}' -> {names.Count} name(s)");
        }

        return names;
    }
}
