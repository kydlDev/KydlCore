// KyLocation.cs - What a mod says about a location of its own (KyLocations): the prefab (with a Location component) and
// where th

using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     What a mod says about a location of its own (KyLocations): the prefab (with a <c>Location</c> component) and
///     where the world generator places it. The defaults are one location, anywhere in the Meadows.
/// </summary>
public sealed class KyLocation
{
    private const float F2_19 = 2.19f;
    private const float F10000 = 10000f;
    private const float Set1000 = 1000f;
    private const float F1000 = 1000f;

    internal ZoneSystem.ZoneLocation Applied;

    /// <summary>The location prefab; it must have a <c>Location</c> component.</summary>
    public GameObject Prefab { get; set; }

    /// <summary>False = the world generator leaves it out.</summary>
    public bool CanSpawn { get; set; } = true;

    /// <summary>The biomes it is placed in.</summary>
    public Heightmap.Biome Biome { get; set; } = Heightmap.Biome.Meadows;

    /// <summary>Towards the edge, the middle or anywhere in the biome.</summary>
    public Heightmap.BiomeArea Area { get; set; } = Heightmap.BiomeArea.Everything;

    /// <summary>How many the generator tries to place.</summary>
    public int Count { get; set; } = 1;

    /// <summary>True = it wins over other locations that would take the same place.</summary>
    public bool Prioritize { get; set; }

    /// <summary>True = as close to the middle of the map as possible.</summary>
    public bool PreferCenter { get; set; }

    /// <summary>True = once a player found one, the others are removed.</summary>
    public bool Unique { get; set; }

    /// <summary>The group name; locations of one group keep <see cref="MinDistanceFromGroup" /> apart.</summary>
    public string Group { get; set; } = "";

    /// <summary>The least distance to another location of the same group.</summary>
    public float MinDistanceFromGroup { get; set; }

    /// <summary>When the map shows its icon (needs <see cref="Icon" />).</summary>
    public KyMapIcon ShowIcon { get; set; } = KyMapIcon.Never;

    /// <summary>The map icon (null = none).</summary>
    public Sprite Icon { get; set; }

    /// <summary>How it is turned.</summary>
    public KyRotation Rotation { get; set; } = KyRotation.Random;

    /// <summary>The lowest height difference of the ground below it.</summary>
    public float MinHeightDelta { get; set; }

    /// <summary>The highest height difference of the ground below it.</summary>
    public float MaxHeightDelta { get; set; } = 2f;

    /// <summary>True = it is placed at the water's edge.</summary>
    public bool SnapToWater { get; set; }

    /// <summary>The forest density range it accepts (above 1.15 the game counts it as forest).</summary>
    public Vector2 ForestThreshold { get; set; } = new(0f, F2_19);

    /// <summary>The distance from the middle of the map (least, most).</summary>
    public Vector2 Distance { get; set; } = new(0f, F10000);

    /// <summary>The height above the sea (lowest, highest).</summary>
    public Vector2 Altitude { get; set; } = new(-Set1000, F1000);

    /// <summary>True = the vegetation inside its outer radius is removed.</summary>
    public bool ClearArea { get; set; }
}
