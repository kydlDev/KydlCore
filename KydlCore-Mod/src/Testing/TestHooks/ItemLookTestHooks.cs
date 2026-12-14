// ItemLookTestHooks.cs - Hooks that look at what a PLAYER sees of a mod's items (user, 2026-11-30: slippers shown as the bare key, whip

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using KydlCore.Common;
using KydlCore.Features.Items.Contracts;
using KydlCore.Features.Items.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     Hooks that look at what a PLAYER sees of a mod's items (user, 2026-11-30: slippers shown as the bare key, whips
///     shown with the mod logo): the name the game displays for every item / piece a mod contributes, its description
///     and its icon, and the real crafting menu at a workbench.
/// </summary>
[SuppressMessage("Major Code Smell", "S3011:Make sure that this accessibility bypass is safe here",
    Justification =
        "The game and BepInEx keep these members private and offer no public way to reach them; every lookup is " +
        "null-checked and logged")]
[SuppressMessage("Major Code Smell", "S3776:Cognitive Complexity of methods should not be too high",
    Justification =
        "Test-only hook: one lab scenario read top to bottom, called only by the TestLab; splitting it would scatter " +
        "the scenario")]
internal static partial class ItemLookTestHooks
{
    private const int Length60 = 60;
    private const int Substring60 = 60;

    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
                                     BindingFlags.NonPublic;

    /// <summary>
    ///     For every non-material KY-Items entry of one mod: the displayed name and description (Localization.Localize
    ///     of the token) and the icon (sprite, texture, size). A name is BAD when it is empty, still holds a "$" or
    ///     "[", or is the bare key; an icon is BAD when it is missing, smaller than 64 px or the texture is named like
    ///     a mod logo ("icon" / "logo" / "banner"). One log line per entry. Expected outcome: "entries E, names bad N,
    ///     descriptions bad D, icons bad I".
    /// </summary>
    [TestHook("kc.itemsLook")]
    private static string ItemsLook(string mod)
    {
        int entries = 0, badName = 0, badDesc = 0, badIcon = 0, sharedIcon = 0;
        var seenIcons = new HashSet<string>();
        Localization loc = Localization.instance;
        foreach (KyEntry e in KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material))
        {
            entries++;
            string token = "", desc = "";
            GameObject go = e.PrefabObject;
            ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
            Piece piece = go != null ? go.GetComponent<Piece>() : null;
            if (drop != null)
            {
                token = drop.m_itemData.m_shared.m_name;
                desc = drop.m_itemData.m_shared.m_description;
            }
            else if (piece != null)
            {
                token = piece.m_name;
                desc = piece.m_description;
            }
            else
            {
                token = e.NameToken;
            }

            string shown = loc != null ? loc.Localize(token ?? "") : token;
            string shownDesc = loc != null ? loc.Localize(desc ?? "") : desc;
            bool nameBad = BadText(shown, token);
            bool descBad = !string.IsNullOrEmpty(desc) && BadText(shownDesc, desc);
            Sprite icon = e.Icon;
            string tex = icon != null && icon.texture != null ? icon.texture.name : "";
            float w = icon != null ? icon.rect.width : 0f, h = icon != null ? icon.rect.height : 0f;
            string lower = (tex + " " + (icon != null ? icon.name : "")).ToLowerInvariant();
            bool iconBad = icon == null || Math.Min(w, h) < 64f || lower.Contains("logo") || lower.Contains("banner") ||
                           tex.Equals("icon", StringComparison.OrdinalIgnoreCase);
            if (nameBad)
            {
                badName++;
            }

            if (descBad)
            {
                badDesc++;
            }

            if (iconBad)
            {
                badIcon++;
            }

            // two items of one mod drawn with the same picture (user, 2026-11-30: whips and crops all alike)
            bool iconShared = icon != null && !seenIcons.Add(icon.name);
            if (iconShared)
            {
                sharedIcon++;
            }

            ModLog.Info(
                $"ItemLook: {e.Prefab} [{e.Kind}] name='{shown}' (token {token}){(nameBad ? " BAD-NAME" : "")} " +
                $"desc='{Trim(shownDesc)}'{(descBad ? " BAD-DESC" : "")} " +
                $"icon={(icon != null ? icon.name : "none")} " +
                $"texture='{tex}'" +
                $" {w:0}x{h:0}{(iconBad ? " BAD-ICON" : "")}{(iconShared ? " SHARED-ICON" : "")}");
        }

        return
            $"entries {entries}, names bad {badName}, descriptions bad {badDesc}, icons bad {badIcon}, icons " +
            $"shared {sharedIcon}";
    }

    private static bool BadText(string shown, string token)
    {
        return ItemLookGuard.BadText(shown, token);
    }

    private static string Trim(string s)
    {
        return s != null && s.Length > Length60 ? s.Substring(0, Substring60) + "..." : s;
    }

    /// <summary>
    ///     Opens the game's own inventory + crafting panel at the crafting station named <paramref name="station" />
    ///     that is closest to the player (spawn it first). Expected outcome: "craft menu open at STATION, N recipe(s)"
    ///     or a reason.
    /// </summary>
    [TestHook("kc.craftMenuOpen")]
    private static string CraftMenuOpen(string station)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return "no local player";
        }

        CraftingStation best = null;
        float bestDistance = float.MaxValue;
        foreach (CraftingStation s in Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None))
        {
            if (!s.gameObject.name.StartsWith(station, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            float d = Vector3.Distance(s.transform.position, player.transform.position);
            if (d < bestDistance)
            {
                best = s;
                bestDistance = d;
            }
        }

        if (best == null)
        {
            return "no crafting station '" + station + "' in the scene";
        }

        InventoryGui gui = InventoryGui.instance;
        if (gui == null)
        {
            return "no InventoryGui";
        }

        typeof(Player).GetMethod("SetCraftingStation", Any)?.Invoke(player, new object[] { best });
        typeof(InventoryGui).GetMethod("Show", Any)?.Invoke(gui, new object[] { null, 0 });
        MethodInfo update = typeof(InventoryGui).GetMethod("UpdateCraftingPanel", Any);
        if (update != null)
        {
            update.Invoke(gui, update.GetParameters().Length == 1 ? new object[] { true } : new object[0]);
        }

        int count = Recipes(gui)?.Count ?? -1;
        return $"craft menu open at {best.gameObject.name} ({bestDistance:0.0} m), {count} recipe(s)";
    }

    /// <summary>
    ///     Selects one recipe in the open crafting panel by the item prefab name. Expected outcome: "selected NAME
    ///     (index I): 'DISPLAYED NAME'" or a reason.
    /// </summary>
    [TestHook("kc.craftMenuSelect")]
    private static string CraftMenuSelect(string prefab)
    {
        InventoryGui gui = InventoryGui.instance;
        if (gui == null)
        {
            return "no InventoryGui";
        }

        IList list = Recipes(gui);
        if (list == null)
        {
            return "recipe list not found";
        }

        for (int i = 0; i < list.Count; i++)
        {
            Recipe recipe = RecipeOf(list[i]);
            if (recipe == null || recipe.m_item == null || !string.Equals(recipe.m_item.gameObject.name, prefab,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            MethodInfo set = typeof(InventoryGui).GetMethod("SetRecipe", Any);
            if (set == null)
            {
                return "InventoryGui.SetRecipe not found";
            }

            set.Invoke(gui, new object[] { i, true });
            string shown = Localization.instance.Localize(recipe.m_item.m_itemData.m_shared.m_name);
            return $"selected {prefab} (index {i}): '{shown}'";
        }

        return "recipe '" + prefab + "' is not in the open crafting panel (" + list.Count + " recipe(s))";
    }

    /// <summary>Closes the inventory panel. Expected outcome: "closed".</summary>
    [TestHook("kc.craftMenuClose")]
    private static string CraftMenuClose()
    {
        InventoryGui.instance?.Hide();
        return "closed";
    }

    /// <summary>
    ///     Which of one mod's items / pieces the local player has LEARNED (the game's known recipes: it shows the "New
    ///     crafting recipe" / "New build piece" popup when one is added). Expected outcome: "known K of N" plus ",
    ///     unknown: prefab, ..." for the ones not learned.
    /// </summary>
    [TestHook("kc.itemsKnown")]
    private static string ItemsKnown(string mod)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return "no local player";
        }

        FieldInfo field = typeof(Player).GetField("m_knownRecipes", Any);
        HashSet<string> known = field != null ? field.GetValue(p) as HashSet<string> : null;
        if (known == null)
        {
            return "known recipes not found";
        }

        int total = 0, got = 0;
        var missing = new StringBuilder();
        foreach (KyEntry e in KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material))
        {
            GameObject go = e.PrefabObject;
            ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
            Piece piece = go != null ? go.GetComponent<Piece>() : null;
            string pieceKey = piece != null ? piece.m_name : null;
            string key = drop != null ? drop.m_itemData.m_shared.m_name : pieceKey;
            if (key == null || !Learnable(e))
            {
                continue; // nothing to learn: an item without an enabled recipe, a piece in no build tool's table
            }

            total++;
            if (known.Contains(key))
            {
                got++;
            }
            else
            {
                missing.Append(missing.Length > 0 ? ", " : "").Append(e.Prefab).Append(Why(p, go, drop));
            }
        }

        string result = "known " + got + " of " + total + (missing.Length > 0 ? ", unknown: " + missing : "");
        ModLog.Info("ItemsKnown: " + mod + " - " + result);
        return result;
    }

    /// <summary>
    ///     Why an unlearned item is still unknown: " [station X lvl N (known L); lacks: material, ...]" from its
    ///     enabled recipe and the player's known stations / materials.
    /// </summary>
    private static string Why(Player p, GameObject go, ItemDrop drop)
    {
        if (drop == null || ObjectDB.instance == null)
        {
            ModLog.Info("Why: not an item");
            return "";
        }

        Recipe recipe = ObjectDB.instance.m_recipes.FirstOrDefault(r =>
            r != null && r.m_enabled && r.m_item != null && r.m_item.gameObject == go);
        if (recipe == null)
        {
            ModLog.Info("Why: no enabled recipe for " + go.name);
            return "";
        }

        var stations = typeof(Player).GetField("m_knownStations", Any)?.GetValue(p) as Dictionary<string, int>;
        var mats = typeof(Player).GetField("m_knownMaterial", Any)?.GetValue(p) as HashSet<string>;
        string station = "none";
        if (recipe.m_craftingStation != null)
        {
            int lvl = -1;
            if (stations != null)
            {
                stations.TryGetValue(recipe.m_craftingStation.m_name, out lvl);
            }

            station = recipe.m_craftingStation.name + " lvl " + recipe.m_minStationLevel + " (known " +
                      (stations != null && stations.ContainsKey(recipe.m_craftingStation.m_name)
                          ? lvl.ToString()
                          : "no") + ")";
        }

        var lacks = new StringBuilder();
        foreach (Piece.Requirement r in recipe.m_resources)
        {
            if (r == null || r.m_resItem == null)
            {
                continue;
            }

            string n = r.m_resItem.m_itemData.m_shared.m_name;
            if (mats == null || !mats.Contains(n))
            {
                lacks.Append(lacks.Length > 0 ? ", " : "").Append(r.m_resItem.name);
            }
        }

        string result = " [station " + station + "; unknown materials: " +
                        (lacks.Length > 0 ? lacks.ToString() : "none") + "]";
        ModLog.Info("Why: " + go.name + result);
        return result;
    }

    private static bool Learnable(KyEntry e)
    {
        GameObject go = e.PrefabObject;
        if (go == null || ObjectDB.instance == null)
        {
            return false;
        }

        if (go.GetComponent<Piece>() != null)
        {
            return ObjectDB.instance.m_items.Any(i =>
                i != null && i.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_buildPieces != null &&
                i.GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces.m_pieces.Contains(go));
        }

        return ObjectDB.instance.m_recipes.Any(r =>
            r != null && r.m_enabled && r.m_item != null && r.m_item.gameObject == go);
    }

    private static string ShownValue(object v)
    {
        return v switch
        {
            null => "null",
            GameObject go => go.activeInHierarchy ? "active" : "inactive",
            ICollection c => "count " + c.Count + Active(c),
            _ => v.ToString()
        };
    }

    private static string Active(ICollection c)
    {
        int slots = 0, shown = 0;
        foreach (object o in c)
        {
            slots++;
            var go = o as GameObject;
            if (go != null && go.activeInHierarchy)
            {
                shown++;
            }
        }

        return " (" + shown + " of " + slots + " slots show a popup)";
    }

    [SuppressMessage("Major Code Smell", "S1168:Empty arrays and collections should be returned instead of null",
        Justification =
            "null means no such list or the file could not be read; callers tell that apart from an empty list")]
    private static IList Recipes(InventoryGui gui)
    {
        FieldInfo field = typeof(InventoryGui).GetField("m_availableRecipes", Any);
        return field != null ? field.GetValue(gui) as IList : null;
    }

    private static Recipe RecipeOf(object pair)
    {
        if (pair == null)
        {
            return null;
        }

        PropertyInfo key = pair.GetType().GetProperty("Key");
        return key != null ? key.GetValue(pair, null) as Recipe : null;
    }
}
