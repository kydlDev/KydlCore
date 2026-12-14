// KyCreatures.Tame.cs - Called when the game's items are set up (CreaturePatches): taming and food of every creature go
// onto its prefa

using HarmonyLib;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

public static partial class KyCreatures
{
    // The game keeps the creature's Tameable in a protected field of its AI.
    private static readonly AccessTools.FieldRef<BaseAI, Tameable> TamableOf =
        AccessTools.FieldRefAccess<BaseAI, Tameable>("m_tamable");

    /// <summary>
    ///     Called when the game's items are set up (CreaturePatches): taming and food of every creature go onto its
    ///     prefab. Expected outcome: the number of creatures updated.
    /// </summary>
    internal static int UpdateAi()
    {
        int updated = 0;
        foreach (KyCreature creature in All)
        {
            GameObject prefab = KyPrefabs.Get(creature.Prefab);
            BaseAI ai = prefab == null ? null : prefab.GetComponent<BaseAI>();
            if (ai != null)
            {
                UpdateTaming(ai, creature);
                UpdateFood(ai as MonsterAI, creature);
                updated++;
            }
        }

        ModLog.Verbose($"KyCreatures.UpdateAi: {updated} of {All.Count} creature(s) updated");
        return updated;
    }

    private static void UpdateTaming(BaseAI ai, KyCreature creature)
    {
        Tameable tameable = ai.GetComponent<Tameable>();
        if (creature.CanBeTamed && tameable == null)
        {
            tameable = ai.gameObject.AddComponent<Tameable>();
            TamableOf(ai) = tameable;
        }
        else if (!creature.CanBeTamed && tameable != null)
        {
            Object.Destroy(tameable);
            TamableOf(ai) = null;
            tameable = null;
        }
        else
        {
            // no other case needs anything here
        }

        if (tameable != null)
        {
            tameable.m_fedDuration = creature.FedDuration;
            tameable.m_tamingTime = creature.TamingTime;
            tameable.m_startsTamed = creature.SpawnsTamed;
        }

        ModLog.Verbose($"KyCreatures.UpdateTaming: '{creature.Prefab}' tameable={tameable != null}");
    }

    private static void UpdateFood(MonsterAI monster, KyCreature creature)
    {
        int found = 0;
        if (monster != null && ObjectDB.instance != null)
        {
            monster.m_consumeItems.Clear();
            foreach (string name in KyCreatureRules.Names(creature.FoodItems))
            {
                ItemDrop item = ObjectDB.instance.GetItemPrefab(name)?.GetComponent<ItemDrop>();
                if (item != null)
                {
                    monster.m_consumeItems.Add(item);
                    found++;
                }
            }
        }

        ModLog.Verbose($"KyCreatures.UpdateFood: '{creature.Prefab}' - {found} food item(s)");
    }
}
