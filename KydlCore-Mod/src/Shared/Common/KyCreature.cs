// KyCreature.cs - What a mod says about one creature of its own (KyCreatures): where and when it spawns and whether it can be ta

using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     What a mod says about one creature of its own (KyCreatures): where and when it spawns and whether it can be
///     tamed. The defaults are a creature that appears everywhere in the Meadows, one at a time.
/// </summary>
public sealed class KyCreature
{
    /// <summary>The creature prefab ("Greyling"-like name of the mod's prefab).</summary>
    public string Prefab = "";

    /// <summary>False = the creature does not spawn on its own.</summary>
    public bool Spawns = true;

    /// <summary>The biomes it spawns in (flags).</summary>
    public Heightmap.Biome Biome = Heightmap.Biome.Meadows;

    /// <summary>The most of them alive near each other.</summary>
    public int Maximum = 1;

    /// <summary>How many appear together (lowest).</summary>
    public int GroupMin = 1;

    /// <summary>How many appear together (highest).</summary>
    public int GroupMax = 1;

    /// <summary>The chance of a spawn at each check, 0 to 100.</summary>
    public float SpawnChance = 100f;

    /// <summary>Seconds between two spawn checks.</summary>
    public int CheckInterval = 600;

    /// <summary>Day, night or both.</summary>
    public KySpawnTime Time = KySpawnTime.Always;

    /// <summary>In forest, outside, or both.</summary>
    public KyForest Forest = KyForest.Both;

    /// <summary>The lowest height above the sea it spawns at.</summary>
    public float MinAltitude = 5f;

    /// <summary>The highest height above the sea it spawns at.</summary>
    public float MaxAltitude = 1000f;

    /// <summary>The world key needed first ("" = none).</summary>
    public string RequiredGlobalKey = "";

    /// <summary>The weather names it needs ("" = any), comma separated: "Rain, Misty".</summary>
    public string RequiredWeather = "";

    /// <summary>True = it may have stars.</summary>
    public bool CanHaveStars = true;

    /// <summary>True = it goes for the player right after it spawns.</summary>
    public bool AttackImmediately;

    /// <summary>True = the creature can be tamed.</summary>
    public bool CanBeTamed;

    /// <summary>Seconds it stays fed after eating.</summary>
    public float FedDuration = 600f;

    /// <summary>Seconds the taming takes.</summary>
    public float TamingTime = 1800f;

    /// <summary>True = it spawns already tamed.</summary>
    public bool SpawnsTamed;

    /// <summary>The item prefabs it eats, comma separated ("Blueberries, Raspberry").</summary>
    public string FoodItems = "";

    internal SpawnSystem.SpawnData SpawnData;
}
