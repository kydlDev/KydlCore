// KyLocation.cs - What a mod says about a location of its own (KyLocations): the prefab (with a Location component) and where th

using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     What a mod says about a location of its own (KyLocations): the prefab (with a <c>Location</c> component) and
///     where the world generator places it. The defaults are one location, anywhere in the Meadows.
/// </summary>
public sealed class KyLocation
{
    /// <summary>The location prefab; it must have a <c>Location</c> component.</summary>
    public GameObject Prefab;

    /// <summary>False = the world generator leaves it out.</summary>
    public bool CanSpawn = true;

    /// <summary>The biomes it is placed in.</summary>
    public Heightmap.Biome Biome = Heightmap.Biome.Meadows;

    /// <summary>Towards the edge, the middle or anywhere in the biome.</summary>
    public Heightmap.BiomeArea Area = Heightmap.BiomeArea.Everything;

    /// <summary>How many the generator tries to place.</summary>
    public int Count = 1;

    /// <summary>True = it wins over other locations that would take the same place.</summary>
    public bool Prioritize;

    /// <summary>True = as close to the middle of the map as possible.</summary>
    public bool PreferCenter;

    /// <summary>True = once a player found one, the others are removed.</summary>
    public bool Unique;

    /// <summary>The group name; locations of one group keep <see cref="MinDistanceFromGroup" /> apart.</summary>
    public string Group = "";

    /// <summary>The least distance to another location of the same group.</summary>
    public float MinDistanceFromGroup;

    /// <summary>When the map shows its icon (needs <see cref="Icon" />).</summary>
    public KyMapIcon ShowIcon = KyMapIcon.Never;

    /// <summary>The map icon (null = none).</summary>
    public Sprite Icon;

    /// <summary>How it is turned.</summary>
    public KyRotation Rotation = KyRotation.Random;

    /// <summary>The lowest height difference of the ground below it.</summary>
    public float MinHeightDelta;

    /// <summary>The highest height difference of the ground below it.</summary>
    public float MaxHeightDelta = 2f;

    /// <summary>True = it is placed at the water's edge.</summary>
    public bool SnapToWater;

    /// <summary>The forest density range it accepts (above 1.15 the game counts it as forest).</summary>
    public Vector2 ForestThreshold = new(0f, 2.19f);

    /// <summary>The distance from the middle of the map (least, most).</summary>
    public Vector2 Distance = new(0f, 10000f);

    /// <summary>The height above the sea (lowest, highest).</summary>
    public Vector2 Altitude = new(-1000f, 1000f);

    /// <summary>True = the vegetation inside its outer radius is removed.</summary>
    public bool ClearArea;

    internal ZoneSystem.ZoneLocation Applied;
}
