// KyRecipeConfig.cs - Makes the recipe of a contribution a setting (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's
// ItemManager

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Features.Items.Domain;
using KydlCore.ServerSync;

namespace KydlCore.Features.Items.Contracts;

/// <summary>
///     Makes the recipe of a contribution a setting (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's ItemManager
///     and PieceManager). Call <see cref="Bind" /> before <see cref="KyItems.Contribute" />: the ingredients, the
///     crafting station, its level and the amount one craft makes come from the mod's config file (the server decides
///     them), and a change - also one sent by the server after joining - updates the recipe in the game at once.
/// </summary>
public static class KyRecipeConfig
{
    /// <summary>Same as the full overload; section take their default values ("").</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Bind(ConfigFile config, ConfigSync sync, KyContribution contribution)
    {
        ModLog.Verbose("KyRecipeConfig.Bind: overload without section (defaults used)");
        return BindCore(ModContexts.For(Assembly.GetCallingAssembly()), config, sync, contribution, "");
    }

    /// <summary>
    ///     Binds "Crafting station", "Station level", "Amount" and "Resources" in section <paramref name="section" />
    ///     (empty = the contribution's display name or prefab name) and puts the values on its recipe. Resources are
    ///     written <c>Wood:10, Stone:5</c> (item prefab, amount, optional amount per quality level). Expected outcome:
    ///     true when the contribution has a recipe that is now driven by the config file.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Bind(ConfigFile config, ConfigSync sync, KyContribution contribution, string section)
    {
        ModLog.Verbose("KyRecipeConfig.Bind: capturing the calling mod");
        return BindCore(ModContexts.For(Assembly.GetCallingAssembly()), config, sync, contribution, section);
    }

    private static bool BindCore(ModContext ctx, ConfigFile config, ConfigSync sync, KyContribution contribution,
        string section)
    {
        bool bound = config != null && contribution != null && contribution.Recipe != null;
        if (bound)
        {
            KyRecipe recipe = contribution.Recipe;
            string group = string.IsNullOrEmpty(section) ? NameOf(contribution) : section;
            ConfigEntry<string> station = Shared(sync, config.Bind(group, "Crafting station",
                recipe.CraftingStation, "The crafting station prefab ('piece_workbench'); empty = no station."));
            ConfigEntry<int> level = Shared(sync, config.Bind(group, "Station level", recipe.MinStationLevel,
                new ConfigDescription("The station level the recipe needs.", new AcceptableValueRange<int>(1, 10))));
            ConfigEntry<int> amount = Shared(sync, config.Bind(group, "Amount", recipe.Amount,
                new ConfigDescription("How many one craft makes (items).", new AcceptableValueRange<int>(1, 999))));
            ConfigEntry<string> resources = Shared(sync, config.Bind(group, "Resources",
                KyRecipeTextRules.Format(IngredientsOf(recipe.Resources)),
                "The ingredients: item prefab, amount, optional amount per quality level - 'Wood:10, Stone:5'."));

            void Apply()
            {
                ModLog.Verbose("KyRecipeConfig.Apply: recipe refreshed from the settings");
                ApplyTo(recipe, station.Value, level.Value, amount.Value, resources.Value);
                KyItems.RefreshRecipe(contribution);
            }

            ApplyTo(recipe, station.Value, level.Value, amount.Value, resources.Value);
            station.SettingChanged += (_, _) => Apply();
            level.SettingChanged += (_, _) => Apply();
            amount.SettingChanged += (_, _) => Apply();
            resources.SettingChanged += (_, _) => Apply();
        }

        ModLog.Verbose(ctx,
            $"KyRecipeConfig.Bind: '{(contribution == null ? "<none>" : contribution.Id)}' - bound={bound}, server " +
            $"decides={IsServerDecided(sync)}");
        return bound;
    }


    /// <summary>
    ///     True when the server decides the recipe settings: the mod needs every player to have it (an admin changes
    ///     the values, the other players get the admin's). A client-only mod keeps them local, every player edits his
    ///     own.
    /// </summary>
    private static bool IsServerDecided(ConfigSync sync)
    {
        bool decided = sync != null && sync.ModRequired;
        ModLog.Verbose(
            $"KyRecipeConfig.IsServerDecided: sync={(sync == null ? "<none>" : sync.Name)} -> the server decides: " +
            $"{decided}");
        return decided;
    }

    private static ConfigEntry<T> Shared<T>(ConfigSync sync, ConfigEntry<T> entry)
    {
        bool server = IsServerDecided(sync);
        ModLog.Verbose(
            $"KyRecipeConfig.Shared: {(entry == null ? "<none>" : entry.Definition.Key)} is " +
            $"{(server ? "shared (an admin changes it)" : "local (every player changes it)")}");
        return server ? KyNetwork.Share(sync, entry) : entry;
    }

    private static void ApplyTo(KyRecipe recipe, string station, int level, int amount, string resources)
    {
        recipe.CraftingStation = station ?? "";
        recipe.MinStationLevel = level;
        recipe.Amount = amount;
        RecipeIngredient[] parsed = KyRecipeTextRules.Parse(resources, out int skipped);
        recipe.Resources = ResourcesOf(parsed);
        ModLog.Verbose($"KyRecipeConfig.ApplyTo: station '{recipe.CraftingStation}' level {level} amount {amount} - " +
                       $"{recipe.Resources.Length} ingredient(s), {skipped} unreadable part(s) skipped");
    }

    private static RecipeIngredient[] IngredientsOf(KyResource[] resources)
    {
        var list = new List<RecipeIngredient>();
        foreach (KyResource resource in resources ?? new KyResource[0])
        {
            if (resource != null)
            {
                list.Add(new RecipeIngredient(resource.Item, resource.Amount, resource.AmountPerLevel));
            }
        }

        ModLog.Verbose($"KyRecipeConfig.IngredientsOf: {list.Count} ingredient(s)");
        return list.ToArray();
    }

    private static KyResource[] ResourcesOf(RecipeIngredient[] ingredients)
    {
        var list = new KyResource[ingredients.Length];
        for (int i = 0; i < ingredients.Length; i++)
        {
            RecipeIngredient ingredient = ingredients[i];
            list[i] = new KyResource(ingredient.Item, ingredient.Amount);
            list[i].AmountPerLevel = ingredient.AmountPerLevel;
        }

        ModLog.Verbose($"KyRecipeConfig.ResourcesOf: {list.Length} resource(s)");
        return list;
    }

    private static string NameOf(KyContribution contribution)
    {
        string fallback = contribution.Prefab != null ? contribution.Prefab.name : contribution.Id;
        string name = !string.IsNullOrEmpty(contribution.DisplayName) ? contribution.DisplayName : fallback;
        ModLog.Verbose($"KyRecipeConfig.NameOf: '{contribution.Id}' -> '{name}'");
        return name;
    }
}
