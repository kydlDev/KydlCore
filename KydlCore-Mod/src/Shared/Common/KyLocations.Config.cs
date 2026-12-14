// KyLocations.Config.cs - Binds where the world generator places the location ("Spawns", "Count", "Biome",
// "Prioritize", "Unique", "Mini

using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.ServerSync;
using UnityEngine;

namespace KydlCore.Common;

public static partial class KyLocations
{
    /// <summary>
    ///     Binds where the world generator places the location ("Spawns", "Count", "Biome", "Prioritize", "Unique",
    ///     "Minimum distance", "Maximum distance") in section <paramref name="section" />; the server decides them.
    ///     They count when a world is generated or loaded. Expected outcome: true when bound.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Bind(ConfigFile config, ConfigSync sync, KyLocation location, string section)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool bound = config != null && location != null;
        if (bound)
        {
            location.CanSpawn = Share(config, sync, section, "Spawns", location.CanSpawn,
                "False = the world generator leaves it out.").Value;
            location.Count = Share(config, sync, section, "Count", location.Count,
                "How many the generator tries to place.").Value;
            location.Biome = Share(config, sync, section, "Biome", location.Biome, "The biomes it is placed in.").Value;
            location.Prioritize = Share(config, sync, section, "Prioritize", location.Prioritize,
                "True = it wins over other locations that would take the same place.").Value;
            location.Unique = Share(config, sync, section, "Unique", location.Unique,
                "True = once a player found one, the others are removed.").Value;
            float nearest = Share(config, sync, section, "Minimum distance", location.Distance.x,
                "The least distance from the middle of the map.").Value;
            float farthest = Share(config, sync, section, "Maximum distance", location.Distance.y,
                "The most distance from the middle of the map.").Value;
            location.Distance = new Vector2(nearest, farthest);
        }

        ModLog.Verbose(ctx, $"KyLocations.Bind: section '{section}' - bound={bound}, server decides={sync != null}");
        return bound;
    }

    private static ConfigEntry<T> Share<T>(ConfigFile config, ConfigSync sync, string section, string key, T value,
        string description)
    {
        ConfigEntry<T> entry = KyNetwork.Share(sync, config.Bind(section, key, value, description));
        ModLog.Verbose($"KyLocations.Share: [{section}] {key} = {entry.Value}");
        return entry;
    }
}
