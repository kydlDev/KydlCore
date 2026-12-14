// KyCreatures.Config.cs - Binds the spawn and taming numbers of in section (the server decides them) and puts a change
// into the game at

using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.ServerSync;

namespace KydlCore.Common;

public static partial class KyCreatures
{
    /// <summary>
    ///     Binds the spawn and taming numbers of <paramref name="creature" /> in section <paramref name="section" />
    ///     (the server decides them) and puts a change into the game at once. Expected outcome: true when bound.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Bind(ConfigFile config, ConfigSync sync, KyCreature creature, string section)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool bound = config != null && creature != null;
        if (bound)
        {
            ConfigEntry<bool> spawns = Share(config, sync, section, "Spawns", creature.Spawns,
                "False = it does not spawn on its own.");
            ConfigEntry<Heightmap.Biome> biome = Share(config, sync, section, "Biome", creature.Biome,
                "The biomes it spawns in.");
            ConfigEntry<int> maximum = Share(config, sync, section, "Maximum", creature.Maximum,
                "The most alive near each other.");
            ConfigEntry<int> groupMin = Share(config, sync, section, "Group size minimum", creature.GroupMin,
                "How many appear together (lowest).");
            ConfigEntry<int> groupMax = Share(config, sync, section, "Group size maximum", creature.GroupMax,
                "How many appear together (highest).");
            ConfigEntry<float> chance = Share(config, sync, section, "Spawn chance", creature.SpawnChance,
                "The chance of a spawn at each check (0 - 100).");
            ConfigEntry<bool> tamed = Share(config, sync, section, "Can be tamed", creature.CanBeTamed,
                "True = the creature can be tamed.");
            ConfigEntry<float> fed = Share(config, sync, section, "Fed duration", creature.FedDuration,
                "Seconds it stays fed after eating.");
            ConfigEntry<float> taming = Share(config, sync, section, "Taming time", creature.TamingTime,
                "Seconds the taming takes.");
            ConfigEntry<string> food = Share(config, sync, section, "Food items", creature.FoodItems,
                "The items it eats, comma separated.");

            void Take()
            {
                ModLog.Verbose("KyCreatures.Take: creature settings applied");
                creature.Spawns = spawns.Value;
                creature.Biome = biome.Value;
                creature.Maximum = maximum.Value;
                creature.GroupMin = groupMin.Value;
                creature.GroupMax = groupMax.Value;
                creature.SpawnChance = chance.Value;
                creature.CanBeTamed = tamed.Value;
                creature.FedDuration = fed.Value;
                creature.TamingTime = taming.Value;
                creature.FoodItems = food.Value;
                if (creature.SpawnData != null)
                {
                    FillSpawnData(creature.SpawnData, creature);
                }

                UpdateAi();
            }

            Take();
            spawns.SettingChanged += (_, _) => Take();
            biome.SettingChanged += (_, _) => Take();
            maximum.SettingChanged += (_, _) => Take();
            groupMin.SettingChanged += (_, _) => Take();
            groupMax.SettingChanged += (_, _) => Take();
            chance.SettingChanged += (_, _) => Take();
            tamed.SettingChanged += (_, _) => Take();
            fed.SettingChanged += (_, _) => Take();
            taming.SettingChanged += (_, _) => Take();
            food.SettingChanged += (_, _) => Take();
        }

        ModLog.Verbose(ctx, $"KyCreatures.Bind: section '{section}' - bound={bound}, server decides={sync != null}");
        return bound;
    }

    private static ConfigEntry<T> Share<T>(ConfigFile config, ConfigSync sync, string section, string key, T value,
        string description)
    {
        ConfigEntry<T> entry = KyNetwork.Share(sync, config.Bind(section, key, value, description));
        ModLog.Verbose($"KyCreatures.Share: [{section}] {key} = {entry.Value}");
        return entry;
    }
}
