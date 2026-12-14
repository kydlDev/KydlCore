// ItemLookTestHooks.Pickup.cs - The real way a player gets a recipe (user, 2026-12-01: no "nocost", spawn what the
// recipes need and have the p

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Items.Contracts;
using KydlCore.Integrations.Harmony;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KydlCore.Testing.TestHooks;

internal static partial class ItemLookTestHooks
{
    private const float Right3 = 3f;
    private const float Plus3 = 3f;

    /// <summary>
    ///     The real way a player gets a recipe (user, 2026-12-01: no "nocost", spawn what the recipes need and have the
    ///     player pick it up): switches the "nocost" cheat off, spawns the crafting stations, a Hammer and every
    ///     ingredient of the items / pieces of one mod next to the local player, and has the player pick the items up
    ///     with the game's own Player.Pickup (that is when the game learns the recipes and queues its "New crafting
    ///     recipe" / "New build piece" popups). Changes the test character. Expected outcome: "nocost off, picked up N:
    ///     ..., stations: ...".
    /// </summary>
    [TestHook("kc.pickupFor")]
    private static string PickupFor(string mod)
    {
        Player p = Player.m_localPlayer;
        if (p == null || ObjectDB.instance == null || ZNetScene.instance == null)
        {
            return "no local player";
        }

        AccessTools.Field(typeof(Player), "m_noPlacementCost")?.SetValue(p, false);

        var needs = new PickupNeeds(KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material).ToList());
        LearnStations(p, needs.Levels);

        // a fresh character: no learned recipes, materials, stations or pieces (user, 2026-12-01)
        p.ResetCharacterKnownItems();
        SetStations(p, needs.Levels);

        UnlockQueueRecorder.OnlyShow(needs.Ours);
        ShowUnlockPopups();

        MethodInfo pickup = AccessTools.Method(typeof(Player), "Pickup",
            new[] { typeof(GameObject), typeof(bool), typeof(bool) });
        if (pickup == null)
        {
            return "Player.Pickup not found";
        }

        (int picked, string names) = PickUpIngredients(p, pickup, needs.Ingredients);
        string spawned = SpawnStations(p, needs.Stations);
        string result = $"nocost off, picked up {picked}: {names}, stations: {(spawned.Length > 0 ? spawned : "none")}";
        ModLog.Info("PickupFor: " + mod + " - " + result);
        return result;
    }

    // a player who owns the stations has built them (and their extensions) before: the game's known stations carry the
    // levels the recipes need
    private static void LearnStations(Player p, Dictionary<string, int> levels)
    {
        var known = AccessTools.Field(typeof(Player), "m_knownStations")?.GetValue(p) as Dictionary<string, int>;
        if (known == null)
        {
            return;
        }

        foreach (KeyValuePair<string, int> kv in levels)
        {
            known[kv.Key] = Math.Max(kv.Value, known.TryGetValue(kv.Key, out int cur) ? cur : 0);
        }
    }

    private static void SetStations(Player p, Dictionary<string, int> levels)
    {
        var known = AccessTools.Field(typeof(Player), "m_knownStations")?.GetValue(p) as Dictionary<string, int>;
        if (known == null)
        {
            return;
        }

        foreach (KeyValuePair<string, int> kv in levels)
        {
            known[kv.Key] = kv.Value;
        }
    }

    // DrakesTestLab hides the unlock popups while it runs (TestRules.HideUnlockPopups, on by default); this test is
    // about seeing them
    private static void ShowUnlockPopups()
    {
        Type rules = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("DrakesTestLab.Bootstrap.TestRules", false)).FirstOrDefault(x => x != null);
        FieldInfo hide = rules != null ? AccessTools.Field(rules, "HideUnlockPopups") : null;
        hide?.SetValue(null, false);
        ModLog.Info("PickupFor: DrakesTestLab HideUnlockPopups " + (hide != null ? "set to false" : "not found"));
    }

    private static (int Picked, string Names) PickUpIngredients(Player p, MethodInfo pickup,
        Dictionary<string, int> ingredients)
    {
        Vector3 at = p.transform.position + p.transform.forward * 1.5f + Vector3.up * 0.5f;
        int picked = 0;
        var names = new StringBuilder();
        foreach (KeyValuePair<string, int> kv in new[] { new KeyValuePair<string, int>("Hammer", 1) }.Concat(
                     ingredients))
        {
            GameObject prefab = ObjectDB.instance.GetItemPrefab(kv.Key);
            if (prefab == null)
            {
                continue;
            }

            GameObject go = Object.Instantiate(prefab, at, Quaternion.identity);
            ItemDrop drop = go.GetComponent<ItemDrop>();
            if (drop != null)
            {
                drop.m_itemData.m_stack = Math.Max(1, Math.Min(kv.Value, drop.m_itemData.m_shared.m_maxStackSize));
            }

            if (pickup.Invoke(p, new object[] { go, false, false }) is bool ok && ok)
            {
                picked++;
                names.Append(names.Length > 0 ? ", " : "").Append(kv.Key).Append(" x").Append(kv.Value);
            }
        }

        return (picked, names.ToString());
    }

    private static string SpawnStations(Player p, IEnumerable<string> stations)
    {
        var spawned = new StringBuilder();
        int n = 0;
        foreach (string st in stations)
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(st);
            if (prefab == null)
            {
                continue;
            }

            Object.Instantiate(prefab, p.transform.position + p.transform.right * (Right3 + Plus3 * n),
                Quaternion.identity);
            n++;
            spawned.Append(spawned.Length > 0 ? ", " : "").Append(st);
        }

        return spawned.ToString();
    }

    /// <summary>
    ///     The game's unlock popups ("New crafting recipe" / "New build piece", MessageHud): every MessageHud field
    ///     with "unlock" in its name with its value (queue lengths, whether the popup object is active), so a test can
    ///     tell a popup is queued or on screen. Expected outcome: "name=value; ...".
    /// </summary>
    [TestHook("kc.unlockPopups")]
    private static string UnlockPopups()
    {
        MessageHud hud = MessageHud.instance;
        if (hud == null)
        {
            return "no MessageHud";
        }

        var sb = new StringBuilder();
        foreach (FieldInfo f in AccessTools.GetDeclaredFields(typeof(MessageHud)))
        {
            if (f.Name.IndexOf("nlock", StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            object v = f.GetValue(hud);
            string shown = ShownValue(v);
            sb.Append(sb.Length > 0 ? "; " : "").Append(f.Name).Append('=').Append(shown);
        }

        sb.Append(sb.Length > 0 ? "; " : "").Append("queued by the game since start=")
            .Append(UnlockQueueRecorder.Count);
        if (UnlockQueueRecorder.Recent.Length > 0)
        {
            sb.Append(" [").Append(UnlockQueueRecorder.Recent).Append(']');
        }

        string result = sb.ToString();
        ModLog.Info("UnlockPopups: " + result);
        return result;
    }

    /// <summary>
    ///     True when the game has nothing left to show of its unlock popups: the unlock queue is empty and no popup
    ///     slot is on screen (the last "New crafting recipe" popup has disappeared). A test waits on this before the
    ///     final screenshot. Expected outcome: true / false.
    /// </summary>
    [TestHook("kc.popupsIdle")]
    private static bool PopupsIdle()
    {
        MessageHud hud = MessageHud.instance;
        if (hud == null)
        {
            ModLog.Info("PopupsIdle: no MessageHud -> true");
            return true;
        }

        int queued = 0, shown = 0;
        foreach (FieldInfo f in AccessTools.GetDeclaredFields(typeof(MessageHud)))
        {
            if (f.Name.IndexOf("nlock", StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            if (!(f.GetValue(hud) is ICollection c))
            {
                continue;
            }

            if (f.Name.IndexOf("Queue", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                queued += c.Count;
            }
            else
            {
                shown += c.Cast<object>().Count(o => o is GameObject go && go != null && go.activeInHierarchy);
            }
        }

        bool idle = queued == 0 && shown == 0;
        ModLog.Info("PopupsIdle: queued=" + queued + " shown=" + shown + " -> " + idle);
        return idle;
    }

    // what the recipes and pieces of one mod's entries need, and the game's names of the entries themselves
    private sealed class PickupNeeds
    {
        internal PickupNeeds(List<KyEntry> entries)
        {
            foreach (Recipe r in ObjectDB.instance.m_recipes)
            {
                if (r != null && r.m_item != null && entries.Any(e => e.PrefabObject == r.m_item.gameObject))
                {
                    Need(r.m_resources, r.m_craftingStation, r.m_minStationLevel);
                }
            }

            foreach (KyEntry e in entries)
            {
                AddEntry(e);
            }
        }

        internal Dictionary<string, int> Ingredients { get; } = new();

        internal HashSet<string> Stations { get; } = new();

        internal Dictionary<string, int> Levels { get; } = new();

        internal HashSet<string> Ours { get; } = new();

        private void AddEntry(KyEntry e)
        {
            Piece piece = e.PrefabObject != null ? e.PrefabObject.GetComponent<Piece>() : null;
            if (piece != null)
            {
                Need(piece.m_resources, piece.m_craftingStation);
            }

            ItemDrop drop = e.PrefabObject != null ? e.PrefabObject.GetComponent<ItemDrop>() : null;
            string pieceKey = piece != null ? piece.m_name : null;
            string key = drop != null ? drop.m_itemData.m_shared.m_name : pieceKey;
            if (key != null)
            {
                Ours.Add(key);
            }
        }

        private void Need(Piece.Requirement[] resources, CraftingStation station, int minLevel = 1)
        {
            if (station != null)
            {
                Stations.Add(station.gameObject.name);
                Levels[station.m_name] = Math.Max(minLevel, Levels.TryGetValue(station.m_name, out int lv) ? lv : 1);
            }

            foreach (Piece.Requirement r in resources ?? Array.Empty<Piece.Requirement>())
            {
                if (r != null && r.m_resItem != null)
                {
                    Ingredients[r.m_resItem.gameObject.name] = Math.Max(r.m_amount,
                        Ingredients.TryGetValue(r.m_resItem.gameObject.name, out int have) ? have : 1);
                }
            }
        }
    }
}
