// KyVegetation.cs - What a mod says about a plant, rock or other thing the world generator scatters (KyVegetation): the
// prefab and

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     What a mod says about a plant, rock or other thing the world generator scatters (KyVegetation): the prefab and
///     how many of it appear in each zone. The defaults are a few single objects in the Meadows.
/// </summary>
public sealed class KyVegetationEntry
{
    /// <summary>The prefab (with a networked object if it must be saved).</summary>
    public GameObject Prefab { get; set; }

    /// <summary>False = the generator leaves it out.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The biomes it appears in.</summary>
    public Heightmap.Biome Biome { get; set; } = Heightmap.Biome.Meadows;

    /// <summary>Towards the edge, the middle or anywhere in the biome.</summary>
    public Heightmap.BiomeArea Area { get; set; } = Heightmap.BiomeArea.Everything;

    /// <summary>The fewest placed in each zone.</summary>
    public float Min { get; set; } = 1f;

    /// <summary>The most placed in each zone.</summary>
    public float Max { get; set; } = 10f;

    /// <summary>The smallest group.</summary>
    public int GroupMin { get; set; } = 1;

    /// <summary>The largest group.</summary>
    public int GroupMax { get; set; } = 1;

    /// <summary>The radius of a group.</summary>
    public float GroupRadius { get; set; } = 4f;

    /// <summary>The smallest scale.</summary>
    public float ScaleMin { get; set; } = 1f;

    /// <summary>The largest scale.</summary>
    public float ScaleMax { get; set; } = 1f;

    /// <summary>The lowest height above the sea.</summary>
    public float MinAltitude { get; set; } = 5f;

    /// <summary>The highest height above the sea.</summary>
    public float MaxAltitude { get; set; } = 1000f;

    /// <summary>True = it also grows inside forest.</summary>
    public bool InForest { get; set; } = true;

    /// <summary>The height off the ground.</summary>
    public float GroundOffset { get; set; }
}

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14). Lets a mod add vegetation to the world generator. <see cref="Add" />
///     in Awake; the zone system gets it each time it sets its locations up (LocationPatches).
/// </summary>
public static class KyVegetation
{
    private static readonly List<KyVegetationEntry> All = new();
    private static readonly Dictionary<KyVegetationEntry, ZoneSystem.ZoneVegetation> Applied = new();

    /// <summary>Expected outcome: true when the entry is kept (false for null or a missing prefab).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Add(KyVegetationEntry entry)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool kept = entry != null && entry.Prefab != null;
        if (kept)
        {
            All.Add(entry);
        }

        ModLog.Verbose(ctx,
            $"KyVegetation.Add: '{(entry == null || entry.Prefab == null ? "<none>" : entry.Prefab.name)}' " +
            $"kept={kept}, total {All.Count}");
        return kept;
    }

    /// <summary>
    ///     Called before the zone system sets its locations up: every entry goes into its vegetation list. Expected
    ///     outcome: the number added.
    /// </summary>
    internal static int AddToZoneSystem(ZoneSystem system)
    {
        foreach (KyVegetationEntry entry in All)
        {
            if (Applied.TryGetValue(entry, out ZoneSystem.ZoneVegetation old))
            {
                system.m_vegetation.Remove(old);
            }

            ZoneSystem.ZoneVegetation vegetation = VegetationOf(entry);
            Applied[entry] = vegetation;
            system.m_vegetation.Add(vegetation);
        }

        ModLog.Verbose($"KyVegetation.AddToZoneSystem: {All.Count} entr(ies) added");
        return All.Count;
    }

    private static ZoneSystem.ZoneVegetation VegetationOf(KyVegetationEntry entry)
    {
        var vegetation = new ZoneSystem.ZoneVegetation
        {
            m_name = entry.Prefab.name,
            m_prefab = entry.Prefab,
            m_enable = entry.Enabled,
            m_biome = entry.Biome,
            m_biomeArea = entry.Area,
            m_min = entry.Min,
            m_max = entry.Max,
            m_groupSizeMin = entry.GroupMin,
            m_groupSizeMax = entry.GroupMax,
            m_groupRadius = entry.GroupRadius,
            m_scaleMin = entry.ScaleMin,
            m_scaleMax = entry.ScaleMax,
            m_minAltitude = entry.MinAltitude,
            m_maxAltitude = entry.MaxAltitude,
            m_inForest = entry.InForest,
            m_groundOffset = entry.GroundOffset
        };
        ModLog.Verbose(
            $"KyVegetation.VegetationOf: '{vegetation.m_name}' " +
            $"biome {vegetation.m_biome}, {vegetation.m_min}-{vegetation.m_max} per zone");
        return vegetation;
    }
}
