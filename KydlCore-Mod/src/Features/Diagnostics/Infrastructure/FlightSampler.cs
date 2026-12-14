// FlightSampler.cs - The game side of the flight recorder: reads what a sample needs from the running game (main thread only)

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Features.Diagnostics.Infrastructure;

/// <summary>
///     The game side of the flight recorder: reads what a sample needs from the running game (main thread only).
///     Everything here is generic (any creature or object); a mod adds its own facts through the function it passes to
///     FlightRecorder.Track.
///     * Environment: frame rate, the game's simulation area (near / total zones - a lower graphics setting shrank it
///     on 2026-11-05 and far trolls froze), the Unity quality level, the local player's position.
///     * An object: position, health, the AI's target, whether it is alerted, who owns it on the network, whether its
///     zone is loaded, and the distance to the local player.
/// </summary>
internal static class FlightSampler
{
    private const string LogFlightSamplerSimulation = "FlightSampler.Simulation";
    private const string LogFlightSamplerSimulation2 = "FlightSampler.Simulation()";
    private const string LogFlightSamplerSimulationReturnsLine46 = "FlightSampler.Simulation: returns \"-\" (line 46)";
    private const string LogFlightSamplerModFacts123 = "FlightSampler.ModFacts:123";
    private const string LogFlightSamplerModFactsReturnsLine123 = "FlightSampler.ModFacts: returns \"\" (line 123)";

    // MonsterAI keeps its target private (STT reads it the same way, TrollGuard)
    private static readonly AccessTools.FieldRef<MonsterAI, Character> TargetOf =
        AccessTools.FieldRefAccess<MonsterAI, Character>("m_targetCreature");

    /// <summary>One environment line: "fps 78 | sim near 2 total 4 | quality 3 High | player (-21, 51, 69)".</summary>
    internal static string Environment(double fps, int tracked)
    {
        if (CoreLog.Due("FlightSampler.Environment", CoreLog.Brief))
        {
            ModLog.Every("FlightSampler.Environment", CoreLog.Brief,
                $"FlightSampler.Environment(fps={CoreLog.Shown(fps)}, tracked={CoreLog.Shown(tracked)})");
        }

        var sb = new StringBuilder();
        sb.Append("fps ").Append(fps.ToString("0", CultureInfo.InvariantCulture));
        sb.Append(" | sim ").Append(Simulation());
        int q = QualitySettings.GetQualityLevel();
        string[] names = QualitySettings.names;
        sb.Append(" | quality ").Append(q).Append(q >= 0 && q < names.Length ? $" {names[q]}" : "");
        Player p = Player.m_localPlayer;
        sb.Append(" | player ").Append(p != null ? Pos(p.transform.position) : "none");
        sb.Append(" | tracked ").Append(tracked);
        {
            string toString = sb.ToString();
            if (CoreLog.Due("FlightSampler.Environment:37", CoreLog.Brief))
            {
                ModLog.Every("FlightSampler.Environment:37", CoreLog.Brief,
                    $"FlightSampler.Environment: returns {CoreLog.Shown(toString)} (line 37)");
            }

            return toString;
        }
    }

    /// <summary>The game's simulation area in zones ("near 2 total 4"), or "-" before the network is up.</summary>
    internal static string Simulation()
    {
        if (CoreLog.Due("FlightSampler.Simulation", CoreLog.Brief))
        {
            ModLog.Every(LogFlightSamplerSimulation, CoreLog.Brief, LogFlightSamplerSimulation2);
        }

        if (ZNet.instance == null)
        {
            {
                if (CoreLog.Due("FlightSampler.Simulation:46", CoreLog.Brief))
                {
                    ModLog.Every("FlightSampler.Simulation:46", CoreLog.Brief,
                        LogFlightSamplerSimulationReturnsLine46);
                }

                return "-";
            }
        }

        SimulationDistance sim = ZNet.instance.GetSyncedSimulationDistance();
        {
            string simulationResult =
                $"near {sim.NearSimulationDistance} " +
                $"total {sim.TotalSimulationDistance}{(sim.IsClassic ? " classic" : "")}";
            if (CoreLog.Due("FlightSampler.Simulation:50", CoreLog.Brief))
            {
                ModLog.Every("FlightSampler.Simulation:50", CoreLog.Brief,
                    $"FlightSampler.Simulation: returns {CoreLog.Shown(simulationResult)} (line 50)");
            }

            return simulationResult;
        }
    }

    /// <summary>
    ///     The generic facts of a loaded object: health, AI target, alerted, network owner, zone loaded, distance to
    ///     the player.
    /// </summary>
    internal static string Facts(Character character, MonsterAI ai, ZNetView view, Vector3 position)
    {
        if (CoreLog.Due("FlightSampler.Facts", CoreLog.Brief))
        {
            ModLog.Every("FlightSampler.Facts", CoreLog.Brief,
                $"FlightSampler.Facts(character={CoreLog.Shown(character)}, ai={CoreLog.Shown(ai)}, " +
                $"view={CoreLog.Shown(view)}, position={CoreLog.Shown(position)})");
        }

        var sb = new StringBuilder();
        if (character != null)
        {
            sb.Append("hp ").Append(character.GetHealth().ToString("0", CultureInfo.InvariantCulture)).Append('/')
                .Append(character.GetMaxHealth().ToString("0", CultureInfo.InvariantCulture));
            if (character.IsDead())
            {
                sb.Append(" DEAD");
            }
        }

        if (ai != null)
        {
            Character target = TargetOf(ai);
            Sep(sb).Append("target ").Append(target != null ? target.name : "none");
            if (ai.IsAlerted())
            {
                sb.Append(", alerted");
            }
        }

        if (view != null && view.IsValid())
        {
            Sep(sb).Append("owner ")
                .Append(view.IsOwner() ? "me" : view.GetZDO().GetOwner().ToString(CultureInfo.InvariantCulture));
        }

        {
            string appendWhere = AppendWhere(sb, position).ToString();
            if (CoreLog.Due("FlightSampler.Facts:83", CoreLog.Brief))
            {
                ModLog.Every("FlightSampler.Facts:83", CoreLog.Brief,
                    $"FlightSampler.Facts: returns {CoreLog.Shown(appendWhere)} (line 83)");
            }

            return appendWhere;
        }
    }

    /// <summary>The facts of an object that is not loaded: only its saved data (ZDO) is left.</summary>
    internal static string UnloadedFacts(ZDO zdo, Vector3 position)
    {
        if (CoreLog.Due("FlightSampler.UnloadedFacts", CoreLog.Brief))
        {
            ModLog.Every("FlightSampler.UnloadedFacts", CoreLog.Brief,
                $"FlightSampler.UnloadedFacts(zdo={CoreLog.Shown(zdo)}, position={CoreLog.Shown(position)})");
        }

        var sb = new StringBuilder("NOT LOADED (saved data only)");
        sb.Append(", owner ")
            .Append(zdo.GetOwner() == 0L ? "nobody" : zdo.GetOwner().ToString(CultureInfo.InvariantCulture));
        {
            string appendWhere = AppendWhere(sb, position).ToString();
            if (CoreLog.Due("FlightSampler.UnloadedFacts:92", CoreLog.Brief))
            {
                ModLog.Every("FlightSampler.UnloadedFacts:92", CoreLog.Brief,
                    $"FlightSampler.UnloadedFacts: returns {CoreLog.Shown(appendWhere)} (line 92)");
            }

            return appendWhere;
        }
    }

    private static StringBuilder AppendWhere(StringBuilder sb, Vector3 position)
    {
        if (CoreLog.Due("FlightSampler.AppendWhere", CoreLog.Brief))
        {
            ModLog.Every("FlightSampler.AppendWhere", CoreLog.Brief,
                $"FlightSampler.AppendWhere(sb={CoreLog.Shown(sb)}, position={CoreLog.Shown(position)})");
        }

        if (ZoneSystem.instance != null && !ZoneSystem.instance.IsZoneLoaded(position))
        {
            Sep(sb).Append("zone NOT loaded");
        }

        Player p = Player.m_localPlayer;
        if (p != null)
        {
            Sep(sb).Append(Vector3.Distance(p.transform.position, position).ToString("0", CultureInfo.InvariantCulture))
                .Append(" m from the player");
        }

        {
            StringBuilder appendWhere = sb;
            if (CoreLog.Due("FlightSampler.AppendWhere:109", CoreLog.Brief))
            {
                ModLog.Every("FlightSampler.AppendWhere:109", CoreLog.Brief,
                    $"FlightSampler.AppendWhere: returns {CoreLog.Shown(appendWhere)} (line 109)");
            }

            return appendWhere;
        }
    }

    private static StringBuilder Sep(StringBuilder sb)
    {
        return sb.Length > 0 ? sb.Append(", ") : sb;
    }

    private static string Pos(Vector3 v)
    {
        return
            $"({v.x.ToString("0", CultureInfo.InvariantCulture)}, {v.y.ToString("0", CultureInfo.InvariantCulture)}," +
            $" {v.z.ToString("0", CultureInfo.InvariantCulture)})";
    }

    /// <summary>A mod's own facts (its function may throw: that is written into the sample, never thrown on).</summary>
    [SuppressMessage("Major Code Smell", "S1696:NullReferenceException should not be caught",
        Justification =
            "The value comes from a game or config object that can go away while it is read; one null check cannot " +
            "cover the whole chain, and the failure is logged")]
    internal static string ModFacts(Func<string> facts)
    {
        if (CoreLog.Due("FlightSampler.ModFacts", CoreLog.Brief))
        {
            ModLog.Every("FlightSampler.ModFacts", CoreLog.Brief, $"FlightSampler.ModFacts(facts={CoreLog.Shown(facts)})");
        }

        if (facts == null)
        {
            {
                if (CoreLog.Due("FlightSampler.ModFacts:123", CoreLog.Brief))
                {
                    ModLog.Every(LogFlightSamplerModFacts123, CoreLog.Brief, LogFlightSamplerModFactsReturnsLine123);
                }

                return "";
            }
        }

        try
        {
            string s = facts();
            {
                string modFacts = string.IsNullOrEmpty(s) ? "" : $" | {s}";
                if (CoreLog.Due("FlightSampler.ModFacts:129", CoreLog.Brief))
                {
                    ModLog.Every("FlightSampler.ModFacts:129", CoreLog.Brief,
                        $"FlightSampler.ModFacts: returns {CoreLog.Shown(modFacts)} (line 129)");
                }

                return modFacts;
            }
        }
        catch (NullReferenceException e)
        {
            {
                string modFactsResult = $" | (the mod's facts failed: {e.Message})";
                if (CoreLog.Due("FlightSampler.ModFacts:133", CoreLog.Brief))
                {
                    ModLog.Every("FlightSampler.ModFacts:133", CoreLog.Brief,
                        $"FlightSampler.ModFacts: returns {CoreLog.Shown(modFactsResult)} (line 133)");
                }

                return modFactsResult;
            }
        }
        catch (Exception e) // last resort: foreign code
        {
            {
                string modFactsValue = $" | (the mod's facts failed: {e.GetType().Name}: {e.Message})";
                if (CoreLog.Due("FlightSampler.ModFacts:137", CoreLog.Brief))
                {
                    ModLog.Every("FlightSampler.ModFacts:137", CoreLog.Brief,
                        $"FlightSampler.ModFacts: returns {CoreLog.Shown(modFactsValue)} (line 137)");
                }

                return modFactsValue;
            }
        }
    }
}
