// KyLocationRules.cs - pure part of KyLocations: the game's flags for a map icon and a rotation.

namespace KydlCore.Core;

/// <summary>When the map shows the icon of a location.</summary>
public enum KyMapIcon
{
    /// No icon.
    Never,

    /// From the start of the world.
    Always,

    /// After a player has found it.
    Explored
}

/// <summary>How a placed location is turned.</summary>
public enum KyRotation
{
    /// As the prefab stands.
    Fixed,

    /// A random direction.
    Random,

    /// Along the slope of the ground.
    Slope
}

/// <summary>The pure part of KyLocations (unit-tested).</summary>
public static class KyLocationRules
{
    /// <summary>Expected outcome: the game's always / placed icon flags of <paramref name="icon" />.</summary>
    public static (bool Always, bool Placed) IconFlags(KyMapIcon icon)
    {
        bool always = icon == KyMapIcon.Always;
        bool placed = icon == KyMapIcon.Explored;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyLocationRules.IconFlags: {icon} -> always {always}, placed {placed}");
        }

        return (always, placed);
    }

    /// <summary>Expected outcome: the game's random / slope rotation flags of <paramref name="rotation" />.</summary>
    public static (bool Random, bool Slope) RotationFlags(KyRotation rotation)
    {
        bool random = rotation == KyRotation.Random;
        bool slope = rotation == KyRotation.Slope;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyLocationRules.RotationFlags: {rotation} -> random {random}, slope {slope}");
        }

        return (random, slope);
    }
}
