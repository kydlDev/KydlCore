// ValheimItems.cs - The Valheim side of KY-Items (KydlCore 1.2.0, D-104)

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Items.Contracts;
using UnityEngine;

namespace KydlCore.Integrations.Valheim;

/// <summary>
///     The Valheim side of KY-Items (KydlCore 1.2.0, D-104). A contribution's prefab goes into the network scene
///     (KyPrefabs), items and their recipes into ObjectDB (every time an ObjectDB wakes up or copies the menu one),
///     pieces into the Hammer's table in the KY-Items build category (KyBuildCategory). Game code: tested in game
///     (TestLab KydlCore suite).
/// </summary>
internal sealed class ValheimItems : IKyGameSide
{
    private static readonly List<KeyValuePair<string, KyContribution>> Pending = new();
    private static readonly List<Action<string>> Listeners = new();
    private static readonly MethodInfo UpdateRegisters = AccessTools.Method(typeof(ObjectDB), "UpdateRegisters");

    public bool Hook(Action<string> refresh)
    {
        bool hooked = refresh != null;
        if (hooked && !Listeners.Contains(refresh))
        {
            Listeners.Add(refresh);
        }

        ModLog.Verbose(
            $"ValheimItems.Hook: listener {(hooked ? "added" : "missing")} - listeners={Listeners.Count} (called " +
            $"after every ObjectDB set-up)");
        return hooked;
    }

    public Piece.PieceCategory? Category
    {
        get
        {
            Piece.PieceCategory? cat = KyBuildCategory.Find(KyItems.CategoryName);
            if (CoreLog.Due("ValheimItems.Category", CoreLog.Normal))
            {
                ModLog.Every("ValheimItems.Category", CoreLog.Normal,
                    $"ValheimItems.Category: '{KyItems.CategoryName}' " +
                    $"= {(cat.HasValue ? ((int)cat.Value).ToString() : "<none>")}");
            }

            return cat;
        }
    }

    public IEnumerable<GameObject> PiecesIn(Piece.PieceCategory category)
    {
        PieceTable table = Hammer();
        List<GameObject> pieces = table == null
            ? new List<GameObject>()
            : table.m_pieces.Where(p =>
                    p != null && p.GetComponent<Piece>() != null && p.GetComponent<Piece>().m_category == category)
                .ToList();
        ModLog.Verbose(
            $"ValheimItems.PiecesIn: category {(int)category} - {pieces.Count} piece(s) (hammer " +
            $"table={table != null})");
        return pieces;
    }

    public KyResult Register(KyContribution contribution, string id)
    {
        if (contribution.Kind == KyKind.Material && contribution.Prefab.GetComponent<ItemDrop>() == null)
        {
            ModLog.Verbose($"ValheimItems.Register: {id} rejected - a material without an ItemDrop");
            return KyResult.Rejected(id,
                "a material added to the game by KydlCore must be an item (ItemDrop); a deposit is added by its mod " +
                "(RegisterInGame = false)");
        }

        if (contribution.Kind == KyKind.Piece && contribution.Prefab.GetComponent<Piece>() == null)
        {
            ModLog.Verbose($"ValheimItems.Register: {id} rejected - a piece without a Piece component");
            return KyResult.Rejected(id, "a piece must have a Piece component");
        }

        KyPrefabs.Add(contribution.Prefab);
        Pending.Add(new KeyValuePair<string, KyContribution>(id, contribution));
        int applied = ObjectDB.instance != null && ObjectDB.instance.m_items.Count > 0
            ? Apply(ObjectDB.instance, true)
            : 0;
        ModLog.Verbose(
            $"ValheimItems.Register: {id} ({contribution.Kind}) kept for the game - pending={Pending.Count}, applied " +
            $"now={applied}");
        return KyResult.Ok(id);
    }

    public bool RefreshRecipe(KyContribution contribution, string id)
    {
        bool updated = false;
        if (contribution != null && contribution.Recipe != null && contribution.Prefab != null)
        {
            if (contribution.Kind == KyKind.Piece)
            {
                Piece piece = contribution.Prefab.GetComponent<Piece>();
                if (piece != null)
                {
                    piece.m_craftingStation = Station(contribution.Recipe.CraftingStation);
                    piece.m_resources = Requirements(contribution.Recipe, id);
                    updated = true;
                }
            }
            else if (ObjectDB.instance != null)
            {
                string name = $"Recipe_{contribution.Prefab.name}";
                Recipe recipe = ObjectDB.instance.m_recipes.Find(r => r != null && r.name == name);
                if (recipe != null)
                {
                    FillRecipe(recipe, contribution, id);
                    updated = true;
                }
            }
            else
            {
                // no other case needs anything here
            }
        }

        ModLog.Verbose($"ValheimItems.RefreshRecipe: {id} - updated={updated}");
        return updated;
    }

    /// <summary>
    ///     ObjectDB woke up (world) or copied the menu one: every contribution goes in, then the registry reads the
    ///     game again. Expected outcome: the number of contributions put in.
    /// </summary>
    internal static int OnObjectDB(ObjectDB db, bool world)
    {
        int applied = Apply(db, world);
        foreach (Action<string> refresh in Listeners.ToArray())
        {
            refresh(world ? "KydlCore registered the items and pieces" : "the menu ObjectDB was copied");
        }

        ModLog.Verbose(
            $"ValheimItems.OnObjectDB: {(world ? "world" : "menu")} ObjectDB ({db.m_items.Count} items) - {applied} " +
            $"contribution(s) put in, listeners={Listeners.Count}");
        return applied;
    }

    private static int Apply(ObjectDB db, bool withPieces)
    {
        int applied = 0;
        if (db == null || db.m_items.Count == 0)
        {
            ModLog.Verbose($"ValheimItems.Apply: no ObjectDB with items yet (db={db != null}) - nothing put in");
            return applied;
        }

        foreach (KeyValuePair<string, KyContribution> kv in Pending)
        {
            KyContribution c = kv.Value;
            bool ok = c.Kind == KyKind.Piece ? withPieces && AddPiece(c, kv.Key) : AddItem(db, c, kv.Key);
            if (ok)
            {
                applied++;
            }
        }

        UpdateRegisters?.Invoke(db, null);
        if (withPieces)
        {
            KyBuildCategory.MarkRefresh();
        }

        ModLog.Verbose(
            $"ValheimItems.Apply: {applied} of {Pending.Count} contribution(s) in ObjectDB '{db.name}' " +
            $"(pieces {(withPieces ? "too" : "skipped: menu")})");
        return applied;
    }

    private static bool AddItem(ObjectDB db, KyContribution c, string id)
    {
        int hash = c.Prefab.name.GetStableHashCode();
        bool known = db.m_items.Any(i => i != null && i.name.GetStableHashCode() == hash);
        if (!known)
        {
            db.m_items.Add(c.Prefab);
        }

        bool recipe = c.Recipe != null && AddRecipe(db, c, id);
        ModLog.Verbose(
            $"ValheimItems.AddItem: {id} '{c.Prefab.name}' {(known ? "already in" : "added to")} ObjectDB, " +
            $"recipe={recipe}");
        return db.m_items.Contains(c.Prefab) || known;
    }

    private static bool AddRecipe(ObjectDB db, KyContribution c, string id)
    {
        string name = $"Recipe_{c.Prefab.name}";
        if (db.m_recipes.Any(r => r != null && r.name == name))
        {
            ModLog.Verbose($"ValheimItems.AddRecipe: {id} '{name}' already in ObjectDB");
            return true;
        }

        Recipe recipe = ScriptableObject.CreateInstance<Recipe>();
        recipe.name = name;
        recipe.m_item = c.Prefab.GetComponent<ItemDrop>();
        recipe.m_enabled = true;
        FillRecipe(recipe, c, id);
        db.m_recipes.Add(recipe);
        ModLog.Verbose(
            $"ValheimItems.AddRecipe: {id} '{name}' - station '{c.Recipe.CraftingStation}' " +
            $"found={recipe.m_craftingStation != null}, " +
            $"level {recipe.m_minStationLevel}, {recipe.m_resources.Length} requirement(s), " +
            $"amount {recipe.m_amount}");
        return recipe.m_item != null;
    }

    // The values of a contribution's KyRecipe on a game recipe (made new or updated after a settings change).
    private static void FillRecipe(Recipe recipe, KyContribution c, string id)
    {
        recipe.m_amount = Math.Max(1, c.Recipe.Amount);
        recipe.m_craftingStation = Station(c.Recipe.CraftingStation);
        recipe.m_minStationLevel = Math.Max(1, c.Recipe.MinStationLevel);
        recipe.m_resources = Requirements(c.Recipe, id);
        ModLog.Verbose($"ValheimItems.FillRecipe: {id} '{recipe.name}' - amount {recipe.m_amount}, level " +
                       $"{recipe.m_minStationLevel}, {recipe.m_resources.Length} requirement(s)");
    }

    private static bool AddPiece(KyContribution c, string id)
    {
        PieceTable table = Hammer();
        Piece piece = c.Prefab.GetComponent<Piece>();
        if (table == null)
        {
            ModLog.Verbose($"ValheimItems.AddPiece: {id} waits - the Hammer's table is not loaded");
            return false;
        }

        piece.m_category = KyBuildCategory.GetOrCreate(KyItems.CategoryName);
        if (c.Recipe != null)
        {
            piece.m_craftingStation = Station(c.Recipe.CraftingStation);
            piece.m_resources = Requirements(c.Recipe, id);
        }

        bool known = table.m_pieces.Contains(c.Prefab);
        if (!known)
        {
            table.m_pieces.Add(c.Prefab);
        }

        ModLog.Verbose(
            $"ValheimItems.AddPiece: {id} '{c.Prefab.name}' {(known ? "already in" : "added to")} the Hammer, " +
            $"category {(int)piece.m_category} ({KyItems.CategoryName}), {piece.m_resources.Length} " +
            $"requirement(s)");
        return table.m_pieces.Contains(c.Prefab);
    }

    private static CraftingStation Station(string name)
    {
        CraftingStation station =
            string.IsNullOrEmpty(name) ? null : KyPrefabs.Get(name)?.GetComponent<CraftingStation>();
        if (!string.IsNullOrEmpty(name) && station == null)
        {
            ModLog.Warn($"ValheimItems: crafting station '{name}' not found - the recipe needs no station");
        }
        else if (CoreLog.IsOn())
        {
            ModLog.Verbose($"ValheimItems.Station: '{name}' -> {(station == null ? "<none>" : station.m_name)}");
        }
        else
        {
            // no other case needs anything here
            CoreLog.Verbose("ValheimItems.Station: logging is off, nothing to write");
        }

        return station;
    }

    private static Piece.Requirement[] Requirements(KyRecipe r, string id)
    {
        var list = new List<Piece.Requirement>();
        foreach (KyResource x in r.Resources ?? new KyResource[0])
        {
            if (x == null || string.IsNullOrEmpty(x.Item))
            {
                continue;
            }

            ItemDrop drop = KyPrefabs.Get(x.Item)?.GetComponent<ItemDrop>();
            if (drop == null)
            {
                ModLog.Warn(
                    $"ValheimItems: {id} needs '{x.Item}', which is not an item in the game - requirement left out");
                continue;
            }

            var requirement = new Piece.Requirement();
            requirement.m_resItem = drop;
            requirement.m_amount = x.Amount;
            requirement.m_amountPerLevel = x.AmountPerLevel;
            requirement.m_recover = x.Recover;
            list.Add(requirement);
        }

        ModLog.Verbose(
            $"ValheimItems.Requirements: {id} - {list.Count} of {(r.Resources ?? new KyResource[0]).Length} " +
            $"requirement(s) resolved");
        return list.ToArray();
    }

    private static PieceTable Hammer()
    {
        GameObject hammer = ObjectDB.instance == null ? null : ObjectDB.instance.GetItemPrefab("Hammer");
        ItemDrop drop = hammer == null ? null : hammer.GetComponent<ItemDrop>();
        PieceTable table = drop == null ? null : drop.m_itemData.m_shared.m_buildPieces;
        if (CoreLog.Due("ValheimItems.Hammer", CoreLog.Normal))
        {
            ModLog.Every("ValheimItems.Hammer", CoreLog.Normal,
                $"ValheimItems.Hammer: hammer={hammer != null}, table={(table == null ? "<none>" : table.name)}");
        }

        return table;
    }
}
