using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using KydlCore.Common;
using KydlCore.Features.Items.Contracts;
using UnityEngine;

namespace KydlCore.Testing.TestHooks;

/// <summary>
/// Hooks that look at what a PLAYER sees of a mod's items (user, 2026-11-30: slippers shown as the bare key, whips shown with the mod logo): the name
/// the game displays for every item / piece a mod contributes, its description and its icon, and the real crafting menu at a workbench.
/// </summary>
internal static class ItemLookTestHooks
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>
    /// For every non-material KY-Items entry of one mod: the displayed name and description (Localization.Localize of the token) and the icon (sprite,
    /// texture, size). A name is BAD when it is empty, still holds a "$" or "[", or is the bare key; an icon is BAD when it is missing, smaller than
    /// 64 px or the texture is named like a mod logo ("icon" / "logo" / "banner"). One log line per entry. Expected outcome:
    /// "entries E, names bad N, descriptions bad D, icons bad I".
    /// </summary>
    [TestHook("kc.itemsLook")]
    static string ItemsLook(string mod)
    {
        int entries = 0, badName = 0, badDesc = 0, badIcon = 0, sharedIcon = 0;
        var seenIcons = new System.Collections.Generic.HashSet<string>();
        var loc = Localization.instance;
        foreach (var e in KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material))
        {
            entries++;
            string token = "", desc = "";
            var go = e.PrefabObject;
            var drop = go != null ? go.GetComponent<ItemDrop>() : null;
            var piece = go != null ? go.GetComponent<Piece>() : null;
            if (drop != null) { token = drop.m_itemData.m_shared.m_name; desc = drop.m_itemData.m_shared.m_description; }
            else if (piece != null) { token = piece.m_name; desc = piece.m_description; }
            else token = e.NameToken;
            string shown = loc != null ? loc.Localize(token ?? "") : token;
            string shownDesc = loc != null ? loc.Localize(desc ?? "") : desc;
            bool nameBad = BadText(shown, token);
            bool descBad = !string.IsNullOrEmpty(desc) && BadText(shownDesc, desc);
            var icon = e.Icon;
            string tex = icon != null && icon.texture != null ? icon.texture.name : "";
            float w = icon != null ? icon.rect.width : 0f, h = icon != null ? icon.rect.height : 0f;
            string lower = (tex + " " + (icon != null ? icon.name : "")).ToLowerInvariant();
            bool iconBad = icon == null || Math.Min(w, h) < 64f || lower.Contains("logo") || lower.Contains("banner") || tex.Equals("icon", StringComparison.OrdinalIgnoreCase);
            if (nameBad) badName++;
            if (descBad) badDesc++;
            if (iconBad) badIcon++;
            bool iconShared = icon != null && !seenIcons.Add(icon.name);   // two items of one mod drawn with the same picture (user, 2026-11-30: whips and crops all alike)
            if (iconShared) sharedIcon++;
            ModLog.Info($"ItemLook: {e.Prefab} [{e.Kind}] name='{shown}' (token {token}){(nameBad ? " BAD-NAME" : "")} desc='{Trim(shownDesc)}'{(descBad ? " BAD-DESC" : "")} icon={(icon != null ? icon.name : "none")} texture='{tex}' {w:0}x{h:0}{(iconBad ? " BAD-ICON" : "")}{(iconShared ? " SHARED-ICON" : "")}");
        }

        return $"entries {entries}, names bad {badName}, descriptions bad {badDesc}, icons bad {badIcon}, icons shared {sharedIcon}";
    }

    static bool BadText(string shown, string token) { return KydlCore.Features.Items.Infrastructure.ItemLookGuard.BadText(shown, token); }

    static string Trim(string s) { return s != null && s.Length > 60 ? s.Substring(0, 60) + "..." : s; }

    /// <summary>
    /// Opens the game's own inventory + crafting panel at the crafting station named <paramref name="station"/> that is closest to the player (spawn it
    /// first). Expected outcome: "craft menu open at STATION, N recipe(s)" or a reason.
    /// </summary>
    [TestHook("kc.craftMenuOpen")]
    static string CraftMenuOpen(string station)
    {
        var player = Player.m_localPlayer;
        if (player == null) return "no local player";
        CraftingStation best = null;
        float bestDistance = float.MaxValue;
        foreach (var s in UnityEngine.Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None))
        {
            if (!s.gameObject.name.StartsWith(station, StringComparison.OrdinalIgnoreCase)) continue;
            float d = Vector3.Distance(s.transform.position, player.transform.position);
            if (d < bestDistance) { best = s; bestDistance = d; }
        }

        if (best == null) return "no crafting station '" + station + "' in the scene";
        var gui = InventoryGui.instance;
        if (gui == null) return "no InventoryGui";
        typeof(Player).GetMethod("SetCraftingStation", Any)?.Invoke(player, new object[] { best });
        typeof(InventoryGui).GetMethod("Show", Any)?.Invoke(gui, new object[] { null, 0 });
        var update = typeof(InventoryGui).GetMethod("UpdateCraftingPanel", Any);
        if (update != null) update.Invoke(gui, update.GetParameters().Length == 1 ? new object[] { true } : new object[0]);
        int count = (Recipes(gui)?.Count) ?? -1;
        return $"craft menu open at {best.gameObject.name} ({bestDistance:0.0} m), {count} recipe(s)";
    }

    /// <summary>Selects one recipe in the open crafting panel by the item prefab name. Expected outcome: "selected NAME (index I): 'DISPLAYED NAME'" or a reason.</summary>
    [TestHook("kc.craftMenuSelect")]
    static string CraftMenuSelect(string prefab)
    {
        var gui = InventoryGui.instance;
        if (gui == null) return "no InventoryGui";
        var list = Recipes(gui);
        if (list == null) return "recipe list not found";
        for (int i = 0; i < list.Count; i++)
        {
            var recipe = RecipeOf(list[i]);
            if (recipe == null || recipe.m_item == null || !string.Equals(recipe.m_item.gameObject.name, prefab, StringComparison.OrdinalIgnoreCase)) continue;
            var set = typeof(InventoryGui).GetMethod("SetRecipe", Any);
            if (set == null) return "InventoryGui.SetRecipe not found";
            set.Invoke(gui, new object[] { i, true });
            string shown = Localization.instance.Localize(recipe.m_item.m_itemData.m_shared.m_name);
            return $"selected {prefab} (index {i}): '{shown}'";
        }

        return "recipe '" + prefab + "' is not in the open crafting panel (" + list.Count + " recipe(s))";
    }

    /// <summary>Closes the inventory panel. Expected outcome: "closed".</summary>
    [TestHook("kc.craftMenuClose")]
    static string CraftMenuClose()
    {
        InventoryGui.instance?.Hide();
        return "closed";
    }

    /// <summary>
    /// Which of one mod's items / pieces the local player has LEARNED (the game's known recipes: it shows the "New crafting recipe" / "New build piece"
    /// popup when one is added). Expected outcome: "known K of N" plus ", unknown: prefab, ..." for the ones not learned.
    /// </summary>
    [TestHook("kc.itemsKnown")]
    static string ItemsKnown(string mod)
    {
        var p = Player.m_localPlayer;
        if (p == null) return "no local player";
        var field = typeof(Player).GetField("m_knownRecipes", Any);
        var known = field != null ? field.GetValue(p) as System.Collections.Generic.HashSet<string> : null;
        if (known == null) return "known recipes not found";
        int total = 0, got = 0;
        var missing = new StringBuilder();
        foreach (var e in KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material))
        {
            var go = e.PrefabObject;
            var drop = go != null ? go.GetComponent<ItemDrop>() : null;
            var piece = go != null ? go.GetComponent<Piece>() : null;
            string key = drop != null ? drop.m_itemData.m_shared.m_name : piece != null ? piece.m_name : null;
            if (key == null) continue;
            total++;
            if (known.Contains(key)) got++; else missing.Append(missing.Length > 0 ? ", " : "").Append(e.Prefab);
        }
        string result = "known " + got + " of " + total + (missing.Length > 0 ? ", unknown: " + missing : "");
        ModLog.Info("ItemsKnown: " + mod + " - " + result);
        return result;
    }

    static IList Recipes(InventoryGui gui)
    {
        var field = typeof(InventoryGui).GetField("m_availableRecipes", Any);
        return field != null ? field.GetValue(gui) as IList : null;
    }

    static Recipe RecipeOf(object pair)
    {
        if (pair == null) return null;
        var key = pair.GetType().GetProperty("Key");
        return key != null ? key.GetValue(pair, null) as Recipe : null;
    }
}
