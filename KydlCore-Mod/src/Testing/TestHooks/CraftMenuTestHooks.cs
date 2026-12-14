// CraftMenuTestHooks.cs - Hooks that open and use the game's own crafting panel (split from ItemLookTestHooks).

using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KydlCore.Testing.TestHooks;

/// <summary>Hooks that open the game's inventory + crafting panel at a station and pick a recipe in it.</summary>
internal static class CraftMenuTestHooks
{
    private static (CraftingStation Station, float Distance) NearestStation(string name, Vector3 from)
    {
        CraftingStation best = null;
        float bestDistance = float.MaxValue;
        foreach (CraftingStation s in Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None)
                     .Where(x => x.gameObject.name.StartsWith(name, StringComparison.OrdinalIgnoreCase)))
        {
            float d = Vector3.Distance(s.transform.position, from);
            if (d < bestDistance)
            {
                best = s;
                bestDistance = d;
            }
        }

        return (best, bestDistance);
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

        (CraftingStation best, float bestDistance) = NearestStation(station, player.transform.position);
        if (best == null)
        {
            return "no crafting station '" + station + "' in the scene";
        }

        InventoryGui gui = InventoryGui.instance;
        if (gui == null)
        {
            return "no InventoryGui";
        }

        AccessTools.Method(typeof(Player), "SetCraftingStation")?.Invoke(player, new object[] { best });
        AccessTools.Method(typeof(InventoryGui), "Show")?.Invoke(gui, new object[] { null, 0 });
        MethodInfo update = AccessTools.Method(typeof(InventoryGui), "UpdateCraftingPanel");
        if (update != null)
        {
            update.Invoke(gui, update.GetParameters().Length == 1 ? new object[] { true } : new object[0]);
        }

        int count = Recipes(gui).Count;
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
        if (list.Count == 0)
        {
            return "recipe list not found or empty";
        }

        for (int i = 0; i < list.Count; i++)
        {
            Recipe recipe = RecipeOf(list[i]);
            if (recipe == null || recipe.m_item == null || !string.Equals(recipe.m_item.gameObject.name, prefab,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            MethodInfo set = AccessTools.Method(typeof(InventoryGui), "SetRecipe");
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

    private static IList Recipes(InventoryGui gui)
    {
        FieldInfo field = AccessTools.Field(typeof(InventoryGui), "m_availableRecipes");
        return (field != null ? field.GetValue(gui) as IList : null) ?? Array.Empty<object>();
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
