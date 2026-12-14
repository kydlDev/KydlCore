// KyCreature.cs - What a mod says about one creature of its own (KyCreatures): where and when it spawns and whether it
// can be ta

using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     What a mod says about one creature of its own (KyCreatures): where and when it spawns and whether it can be
///     tamed. The defaults are a creature that appears everywhere in the Meadows, one at a time.
/// </summary>
public sealed class KyCreature
{
    internal SpawnSystem.SpawnData SpawnData;

    /// <summary>The creature prefab ("Greyling"-like name of the mod's prefab).</summary>
    public string Prefab { get; set; } = "";

    /// <summary>False = the creature does not spawn on its own.</summary>
    public bool Spawns { get; set; } = true;

    /// <summary>The biomes it spawns in (flags).</summary>
    public Heightmap.Biome Biome { get; set; } = Heightmap.Biome.Meadows;

    /// <summary>The most of them alive near each other.</summary>
    public int Maximum { get; set; } = 1;

    /// <summary>How many appear together (lowest).</summary>
    public int GroupMin { get; set; } = 1;

    /// <summary>How many appear together (highest).</summary>
    public int GroupMax { get; set; } = 1;

    /// <summary>The chance of a spawn at each check, 0 to 100.</summary>
    public float SpawnChance { get; set; } = 100f;

    /// <summary>Seconds between two spawn checks.</summary>
    public int CheckInterval { get; set; } = 600;

    /// <summary>Day, night or both.</summary>
    public KySpawnTime Time { get; set; } = KySpawnTime.Always;

    /// <summary>In forest, outside, or both.</summary>
    public KyForest Forest { get; set; } = KyForest.Both;

    /// <summary>The lowest height above the sea it spawns at.</summary>
    public float MinAltitude { get; set; } = 5f;

    /// <summary>The highest height above the sea it spawns at.</summary>
    public float MaxAltitude { get; set; } = 1000f;

    /// <summary>The world key needed first ("" = none).</summary>
    public string RequiredGlobalKey { get; set; } = "";

    /// <summary>The weather names it needs ("" = any), comma separated: "Rain, Misty".</summary>
    public string RequiredWeather { get; set; } = "";

    /// <summary>True = it may have stars.</summary>
    public bool CanHaveStars { get; set; } = true;

    /// <summary>True = it goes for the player right after it spawns.</summary>
    public bool AttackImmediately { get; set; }

    /// <summary>True = the creature can be tamed.</summary>
    public bool CanBeTamed { get; set; }

    /// <summary>Seconds it stays fed after eating.</summary>
    public float FedDuration { get; set; } = 600f;

    /// <summary>Seconds the taming takes.</summary>
    public float TamingTime { get; set; } = 1800f;

    /// <summary>True = it spawns already tamed.</summary>
    public bool SpawnsTamed { get; set; }

    /// <summary>The item prefabs it eats, comma separated ("Blueberries, Raspberry").</summary>
    public string FoodItems { get; set; } = "";
}
