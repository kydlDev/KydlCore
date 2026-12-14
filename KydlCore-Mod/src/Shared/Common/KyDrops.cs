// KyDrops.cs - One drop of an item from a creature: which creature, which item, the chance and the amounts

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.Core;
using KydlCore.ServerSync;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>One drop of an item from a creature: which creature, which item, the chance and the amounts.</summary>
public sealed class KyDrop
{
    internal CharacterDrop.Drop Applied;

    internal CharacterDrop AppliedTo;

    /// <summary>The creature prefab ("Boar", "Troll").</summary>
    public string Creature { get; set; } = "";

    /// <summary>The item prefab that drops.</summary>
    public string Item { get; set; } = "";

    /// <summary>The chance of a drop, 0 to 1.</summary>
    public float Chance { get; set; } = 1f;

    /// <summary>The lowest amount.</summary>
    public int Min { get; set; } = 1;

    /// <summary>The highest amount.</summary>
    public int Max { get; set; } = 1;

    /// <summary>True = a higher-star creature drops more.</summary>
    public bool LevelMultiplier { get; set; } = true;
}

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's ItemManager). Lets a mod make creatures drop its
///     items. <see cref="Add" /> in Awake; the drops go onto the creature prefabs every time the game's prefabs are set
///     up, and a changed setting moves them at once.
/// </summary>
public static class KyDrops
{
    private static readonly List<KyDrop> All = new();

    /// <summary>Expected outcome: true when the drop is kept (false for null or a missing creature / item).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Add(KyDrop drop)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool kept = drop != null && !string.IsNullOrEmpty(drop.Creature) && !string.IsNullOrEmpty(drop.Item);
        if (kept)
        {
            All.Add(drop);
            if (ZNetScene.instance != null)
            {
                ApplyOne(drop);
            }
        }

        ModLog.Verbose(ctx,
            $"KyDrops.Add: '{(drop == null ? "<none>" : drop.Item + " from " + drop.Creature)}' kept={kept}, total " +
            $"{All.Count}");
        return kept;
    }

    /// <summary>
    ///     Binds "Drop chance", "Drop minimum" and "Drop maximum" in section <paramref name="section" /> (the server
    ///     decides them) and applies them on every change. Expected outcome: true when bound.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Bind(ConfigFile config, ConfigSync sync, KyDrop drop, string section)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool bound = config != null && drop != null;
        if (bound)
        {
            ConfigEntry<float> chance = KyNetwork.Share(sync, config.Bind(section, "Drop chance", drop.Chance,
                new ConfigDescription("The chance of a drop (0 - 1).", new AcceptableValueRange<float>(0f, 1f))));
            ConfigEntry<int> min = KyNetwork.Share(sync, config.Bind(section, "Drop minimum", drop.Min,
                new ConfigDescription("The lowest amount.", new AcceptableValueRange<int>(0, 999))));
            ConfigEntry<int> max = KyNetwork.Share(sync, config.Bind(section, "Drop maximum", drop.Max,
                new ConfigDescription("The highest amount.", new AcceptableValueRange<int>(0, 999))));

            void Take()
            {
                ModLog.Verbose("KyDrops.Take: drop settings applied");
                drop.Chance = chance.Value;
                drop.Min = min.Value;
                drop.Max = max.Value;
                ApplyOne(drop);
            }

            Take();
            chance.SettingChanged += (_, _) => Take();
            min.SettingChanged += (_, _) => Take();
            max.SettingChanged += (_, _) => Take();
        }

        ModLog.Verbose(ctx, $"KyDrops.Bind: section '{section}' - bound={bound}");
        return bound;
    }

    /// <summary>Puts every drop on its creature. Expected outcome: the number of drops now on a creature.</summary>
    internal static int Apply()
    {
        int active = 0;
        foreach (KyDrop drop in All)
        {
            if (ApplyOne(drop))
            {
                active++;
            }
        }

        ModLog.Verbose($"KyDrops.Apply: {active} of {All.Count} drop(s) on a creature");
        return active;
    }

    private static bool ApplyOne(KyDrop drop)
    {
        if (drop.AppliedTo != null)
        {
            drop.AppliedTo.m_drops.Remove(drop.Applied);
            drop.AppliedTo = null;
            drop.Applied = null;
        }

        GameObject creature = KyPrefabs.Get(drop.Creature);
        GameObject item = KyPrefabs.Get(drop.Item);
        CharacterDrop table = creature == null ? null : creature.GetComponent<CharacterDrop>();
        bool active = table != null && item != null && item.GetComponent<ItemDrop>() != null;
        if (active)
        {
            drop.Applied = new CharacterDrop.Drop
            {
                m_prefab = item,
                m_amountMin = drop.Min,
                m_amountMax = KyWorldRules.MaxAmount(drop.Min, drop.Max),
                m_chance = KyWorldRules.Chance(drop.Chance),
                m_levelMultiplier = drop.LevelMultiplier
            };
            drop.AppliedTo = table;
            table.m_drops.Add(drop.Applied);
        }

        ModLog.Verbose(
            $"KyDrops.ApplyOne: '{drop.Item}' from '{drop.Creature}' - creature found={creature != null}, drop table " +
            $"found={table != null}, item found={item != null}, active={active}");
        return active;
    }
}
