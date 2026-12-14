// KyConversions.cs - One thing a station turns into an item: Input goes in, Output comes out, in the station Station (a
// Smelter pie

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.ServerSync;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     One thing a station turns into an item: <c>Input</c> goes in, <c>Output</c> comes out, in the station
///     <c>Station</c> (a Smelter piece such as "smelter", "charcoal_kiln", "blastfurnace", "windmill",
///     "piece_spinningwheel", "eitrrefinery"). Names are prefab names.
/// </summary>
public sealed class KyConversion
{
    internal Smelter.ItemConversion Applied;

    internal Smelter AppliedTo;

    /// <summary>The item put in.</summary>
    public string Input { get; set; } = "";

    /// <summary>The item that comes out.</summary>
    public string Output { get; set; } = "";

    /// <summary>The station prefab ("" = switched off).</summary>
    public string Station { get; set; } = "smelter";
}

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's ItemManager). Lets a mod add what a smelter, kiln,
///     furnace, windmill, spinning wheel or refinery turns into its item. <see cref="Add" /> in Awake; the conversions
///     go into the stations every time the game's prefabs are set up.
/// </summary>
public static class KyConversions
{
    private static readonly List<KyConversion> All = new();

    /// <summary>
    ///     Expected outcome: true when the conversion is kept (false for null or an empty input / output).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Add(KyConversion conversion)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool kept = conversion != null && !string.IsNullOrEmpty(conversion.Input) &&
                    !string.IsNullOrEmpty(conversion.Output);
        if (kept)
        {
            All.Add(conversion);
            if (ZNetScene.instance != null)
            {
                Apply();
            }
        }

        ModLog.Verbose(ctx,
            $"KyConversions.Add: '{(conversion == null ? "<none>" : conversion.Input + " -> " + conversion.Output)}' " +
            $"kept={kept}, total {All.Count}");
        return kept;
    }

    /// <summary>
    ///     Binds "Input", "Station" (empty = switched off) in section <paramref name="section" /> and applies them on
    ///     every change; the server decides them. Expected outcome: true when bound.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Bind(ConfigFile config, ConfigSync sync, KyConversion conversion, string section)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool bound = config != null && conversion != null;
        if (bound)
        {
            ConfigEntry<string> input = KyNetwork.Share(sync,
                config.Bind(section, "Conversion input", conversion.Input, "The item put into the station."));
            ConfigEntry<string> station = KyNetwork.Share(sync, config.Bind(section, "Conversion station",
                conversion.Station, "The station prefab ('smelter', 'charcoal_kiln', 'blastfurnace', 'windmill', " +
                                    "'piece_spinningwheel', 'eitrrefinery'); empty = switched off."));
            conversion.Input = input.Value;
            conversion.Station = station.Value;
            input.SettingChanged += (_, _) => Changed(conversion, input.Value, station.Value);
            station.SettingChanged += (_, _) => Changed(conversion, input.Value, station.Value);
        }

        ModLog.Verbose(ctx, $"KyConversions.Bind: section '{section}' - bound={bound}");
        return bound;
    }

    /// <summary>
    ///     Puts every conversion into its station (and takes a changed one out of the old). Called when the game's
    ///     prefabs are set up. Expected outcome: the number of conversions now in a station.
    /// </summary>
    internal static int Apply()
    {
        int active = 0;
        foreach (KyConversion conversion in All)
        {
            if (ApplyOne(conversion))
            {
                active++;
            }
        }

        ModLog.Verbose($"KyConversions.Apply: {active} of {All.Count} conversion(s) in a station");
        return active;
    }

    private static void Changed(KyConversion conversion, string input, string station)
    {
        conversion.Input = input;
        conversion.Station = station;
        bool active = ApplyOne(conversion);
        ModLog.Verbose(
            $"KyConversions.Changed: '{conversion.Input} -> {conversion.Output}' in '{station}' - active={active}");
    }

    private static bool ApplyOne(KyConversion conversion)
    {
        if (conversion.AppliedTo != null)
        {
            conversion.AppliedTo.m_conversion.Remove(conversion.Applied);
            conversion.AppliedTo = null;
            conversion.Applied = null;
        }

        ItemDrop from = ItemOf(conversion.Input);
        ItemDrop to = ItemOf(conversion.Output);
        GameObject stationPrefab =
            string.IsNullOrEmpty(conversion.Station) ? null : KyPrefabs.Get(conversion.Station);
        Smelter smelter = stationPrefab == null ? null : stationPrefab.GetComponent<Smelter>();
        bool active = from != null && to != null && smelter != null;
        if (active)
        {
            conversion.Applied = new Smelter.ItemConversion { m_from = from, m_to = to };
            conversion.AppliedTo = smelter;
            smelter.m_conversion.Add(conversion.Applied);
        }

        ModLog.Verbose(
            $"KyConversions.ApplyOne: '{conversion.Input}' -> '{conversion.Output}' in '{conversion.Station}' - " +
            $"input found={from != null}, output found={to != null}, station found={smelter != null}");
        return active;
    }

    private static ItemDrop ItemOf(string prefab)
    {
        GameObject go = string.IsNullOrEmpty(prefab) ? null : KyPrefabs.Get(prefab);
        ItemDrop drop = go == null ? null : go.GetComponent<ItemDrop>();
        ModLog.Verbose($"KyConversions.ItemOf: '{prefab}' -> {(drop == null ? "<none>" : drop.name)}");
        return drop;
    }
}
