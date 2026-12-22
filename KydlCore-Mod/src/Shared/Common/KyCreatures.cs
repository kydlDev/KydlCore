// KyCreatures.cs - SHARED (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's CreatureManager)

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's CreatureManager). Lets a mod make its creature spawn
///     in the world and be tamed. <see cref="Add" /> a <see cref="KyCreature" /> in Awake (the prefab itself goes in
///     through KyPrefabs.Add); the spawn rules go into the game's spawn system each time it starts, the taming into the
///     creature each time the game's items are set up. <see cref="Bind" /> makes the numbers settings the server
///     decides.
/// </summary>
public static partial class KyCreatures
{
    private static readonly List<KyCreature> All = new();

    /// <summary>Expected outcome: true when the creature is kept (false for null or an empty prefab name).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Add(KyCreature creature)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool kept = creature != null && !string.IsNullOrEmpty(creature.Prefab);
        if (kept)
        {
            All.Add(creature);
        }

        ModLog.Verbose(ctx,
            $"KyCreatures.Add: '{(creature == null ? "<none>" : creature.Prefab)}' kept={kept}, total {All.Count}");
        return kept;
    }

    /// <summary>
    ///     Called when the game's SpawnSystem starts (CreaturePatches): the spawn rules of every creature go into the
    ///     first spawn list (the ones of an earlier start are taken out first). Expected outcome: the number of rules
    ///     put in.
    /// </summary>
    internal static int AddToSpawnSystem(SpawnSystem system)
    {
        int put = 0;
        if (system.m_spawnLists != null && system.m_spawnLists.Count > 0)
        {
            SpawnSystemList list = system.m_spawnLists[0];
            foreach (KyCreature creature in All)
            {
                if (creature.SpawnData != null)
                {
                    list.m_spawners.Remove(creature.SpawnData);
                    creature.SpawnData = null;
                }

                GameObject prefab = KyPrefabs.Get(creature.Prefab);
                if (prefab != null && creature.Spawns)
                {
                    creature.SpawnData = new SpawnSystem.SpawnData { m_name = creature.Prefab, m_prefab = prefab };
                    FillSpawnData(creature.SpawnData, creature);
                    list.m_spawners.Add(creature.SpawnData);
                    put++;
                }
            }
        }

        ModLog.Verbose($"KyCreatures.AddToSpawnSystem: {put} of {All.Count} spawn rule(s) put in");
        return put;
    }

    private static void FillSpawnData(SpawnSystem.SpawnData data, KyCreature creature)
    {
        (bool atDay, bool atNight) = KyCreatureRules.TimeFlags(creature.Time);
        (bool inForest, bool outsideForest) = KyCreatureRules.ForestFlags(creature.Forest);
        data.m_enabled = creature.Spawns;
        data.m_biome = creature.Biome;
        data.m_maxSpawned = creature.Maximum;
        data.m_spawnInterval = creature.CheckInterval;
        data.m_spawnChance = creature.SpawnChance;
        data.m_groupSizeMin = creature.GroupMin;
        data.m_groupSizeMax = creature.GroupMax < creature.GroupMin ? creature.GroupMin : creature.GroupMax;
        data.m_spawnAtDay = atDay;
        data.m_spawnAtNight = atNight;
        data.m_inForest = inForest;
        data.m_outsideForest = outsideForest;
        data.m_minAltitude = creature.MinAltitude;
        data.m_maxAltitude = creature.MaxAltitude;
        data.m_requiredGlobalKey = creature.RequiredGlobalKey ?? "";
        data.m_requiredEnvironments = new List<string>(KyCreatureRules.Names(creature.RequiredWeather));
        data.m_huntPlayer = creature.AttackImmediately;
        data.m_maxLevel = KyCreatureRules.MaxLevel(creature.CanHaveStars);
        ModLog.Verbose(
            $"KyCreatures.FillSpawnData: '{creature.Prefab}' biome {creature.Biome}, max {creature.Maximum}, group " +
            $"{data.m_groupSizeMin}-{data.m_groupSizeMax}, chance {creature.SpawnChance}");
    }
}
