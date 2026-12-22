// TestArena.cs - The shared TestLab arena (MIGRATION_DECISIONS C26, lessons TESTLAB_PLAYBOOK "Geometry", from
// SteveTheTroll D-1

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     The shared TestLab arena (MIGRATION_DECISIONS C26, lessons TESTLAB_PLAYBOOK "Geometry", from SteveTheTroll D-171
///     / D-172; user 2026-11-02: "spawn player at least 50 m away from spawn", 2026-11-03: "spawning the player further
///     away from spawn point"). Every test of every mod starts with the mod's ` <mod>
///         .arena` hook, which calls <see cref="MovePlayer" />: the player stands on the SAME open spot,
///         <see cref="ArenaMetres" /> from the lab's start (away from the lab house and the boss-trophy stones), faces
///         world +z (so a test's dz > 0 is in FRONT of the player), god mode on, velocity and fall height reset. The
///         spot is chosen once per game session: of 16 directions, the flattest dry 40 x 40 m area. Game code (compiled
///         into every mod; only test hooks call it).
/// </summary>
public static class TestArena
{
    private const float Plus0_3 = 0.3f;
    private const int K16 = 16;
    private const float X5 = 5f;
    private const float Z5 = 5f;
    private const float Plus0_2 = 0.2f;

    private const string RankZeroOwner = "SteveTheTroll";
    private static Vector3[] _ranked;
    private static bool _known;
    private static Vector3 _start;
    private static readonly Dictionary<string, Vector3> Spots = new(); // the test spot of each mod (by mod name)

    private static readonly AccessTools.FieldRef<Character, float> MaxAirAltitude =
        AccessTools.FieldRefAccess<Character, float>("m_maxAirAltitude");

    public static float ArenaMetres { get; } = 70f;

    public static float AreaHalf { get; } = 20f;

    public static float MaxWater { get; } = 0.1f;

    /// Spawn creatures / objects at least this far from the player, in front of it (lessons: a creature next to /
    /// behind the player walks into it).
    public static float MinSpawnMetres { get; } = 16f;

    /// AppDomain keys of the session-wide arena (SteveTheTroll's own TestArena uses the same keys until it is ported).
    public static string StartKey { get; } = "Kydl.TestArena.Start";

    public static string SpotKey { get; } = "Kydl.TestArena.Spot";

    public static string RankedKey { get; } = "Kydl.TestArena.Ranked";

    public static string LanesKey { get; } = "Kydl.TestArena.Lanes";

    /// The chosen spot (zero before the first MovePlayer).
    public static Vector3 Spot
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        get => Spots.TryGetValue(ModContexts.For(Assembly.GetCallingAssembly()).Name, out Vector3 s) ? s : default;
    }

    /// Moves the local player to the arena spot. Expected outcome: "arena at (x, y, z), N m from the lab start, god
    /// mode True" or "no player".
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string MovePlayer()
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (CoreLog.IsOn())
            {
                ModLog.Verbose("TestArena.MovePlayer: returns \"no player\" (line 40)");
            }

            return "no player";
        }

        if (!_known)
        {
            _known = true;
            // ONE lab start for every mod in the session, but each mod its OWN spot (ecosystem runs 20261103-1053 /
            // -1123): sharing one spot put the tar pits / pools / chests of earlier suites into SteveTheTroll's long
            // routes. The 16 directions are ranked by flatness once (shared through the AppDomain; SteveTheTroll's own
            // arena reads the same keys); SteveTheTroll keeps rank 0 (its long-route tests were tuned there, D-171),
            // every other mod takes the next free rank in the order it first asks.
            AppDomain domain = AppDomain.CurrentDomain;
            if (domain.GetData(StartKey) is Vector3 s0 && domain.GetData(RankedKey) is Vector3[] ranked0)
            {
                _start = s0;
                _ranked = ranked0;
            }
            else
            {
                _start = domain.GetData(StartKey) is Vector3 st
                    ? st
                    : p.transform.position; // SteveTheTroll's own arena may have set the start first
                _ranked = Rank(ctx, _start);
                domain.SetData(StartKey, _start);
                domain.SetData(RankedKey, _ranked);
                domain.SetData(SpotKey, _ranked[0]); // SteveTheTroll's own TestArena reads this one
            }
        }

        if (!Spots.TryGetValue(ctx.Name, out Vector3 spot))
        {
            spot = LaneOf(ctx.Name);
            Spots[ctx.Name] = spot;
            ModLog.Info(ctx,
                $"TestArena: lab start {_start.ToString("F0")} -> test spot of {ctx.Name} {spot.ToString("F0")} " +
                $"({Flat(spot - _start).ToString("F0")} m away)");
        }

        string cleaned = TestWorldCleanup.Run(ctx, spot);
        Place(p, spot, Quaternion.identity);
        if (!p.InGodMode())
        {
            p.SetGodMode(true);
        }

        float away = Flat(p.transform.position - _start);
        ModLog.Check(ctx, "TestArena: distance from the lab start", away, ArenaMetres, 1f, "m");
        return
            $"arena at {spot.ToString("F0")}, {away.ToString("F0")} m from the lab start, god " +
            $"mode {p.InGodMode()}, {cleaned}";
    }

    /// A point `dx`, `dz` metres from the player AS IT STANDS NOW, pushed out to at least <see cref="MinSpawnMetres" />
    /// and set on the ground. Throws when the offset is not in front of the player (a test must spawn in front: dz > 0
    /// after MovePlayer). Expected outcome: the point.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Vector3 InFront(float dx, float dz)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        Player p = Player.m_localPlayer;
        var off = new Vector3(dx, 0f, dz);
        Vector3 fwd = p.GetLookDir();
        fwd.y = 0f;
        if (Vector3.Dot(off, fwd) <= 0f)
        {
            throw new ArgumentException(
                $"offset ({dx}, {dz}) is not in front of the player - spawn in front (lessons D-172)");
        }

        if (off.magnitude < MinSpawnMetres)
        {
            off = off.normalized * MinSpawnMetres;
        }

        Vector3 at = p.transform.position + off;
        at.y = ZoneSystem.instance.GetGroundHeight(at) + Plus0_3;
        ModLog.Verbose(ctx,
            $"TestArena: spawn point {off.magnitude.ToString("F1")} m in front of the player at {at.ToString("F0")}");
        return at;
    }

    // Puts the player there AT ONCE (TeleportTo finishes frames later, after the area loads: a later step could run
    // before it); velocity and fall height reset (D-172).
    private static void Place(Player p, Vector3 to, Quaternion rot)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"TestArena.Place(p={CoreLog.Shown(p)}, to={CoreLog.Shown(to)}, rot={CoreLog.Shown(rot)})");
        }

        Rigidbody body = p.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.position = to;
            body.rotation = rot;
        }

        p.transform.position = to;
        p.transform.rotation = rot;
        p.SetLookDir(rot * Vector3.forward);
        MaxAirAltitude(p) = to.y;
        if (ZNet.instance != null)
        {
            ZNet.instance.SetReferencePosition(to);
        }
    }

    private static float Flat(Vector3 v)
    {
        v.y = 0f;

        if (CoreLog.IsOn())
        {
            ModLog.Every("TestArena.Flat:177", CoreLog.Brief, "TestArena.Flat returns");
        }

        return v.magnitude;
    }

    /// The lane of a mod: rank 0 for SteveTheTroll, the next free rank (1, 2, ...) for every other mod, kept for the
    /// whole session.
    private static Vector3 LaneOf(string mod)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"TestArena.LaneOf(mod={CoreLog.Shown(mod)})");
        }

        AppDomain domain = AppDomain.CurrentDomain;
        var lanes = domain.GetData(LanesKey) as Dictionary<string, int>;
        if (lanes == null)
        {
            lanes = new Dictionary<string, int>();
            domain.SetData(LanesKey, lanes);
        }

        int rank;
        if (!lanes.TryGetValue(mod, out rank))
        {
            rank = mod == RankZeroOwner ? 0 : 1 + lanes.Count(kv => kv.Key != RankZeroOwner);
            lanes[mod] = rank;
        }

        {
            Vector3 laneOf = _ranked[rank % _ranked.Length];
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"TestArena.LaneOf: returns {CoreLog.Shown(laneOf)} (line 117)");
            }

            return laneOf;
        }
    }

    /// Lowest and highest ground and whether any of the 40 x 40 m area is under water.
    private static (float Lo, float Hi, bool Wet) Survey(ModContext ctx, ZoneSystem zs, Vector3 c)
    {
        float lo = float.MaxValue, hi = float.MinValue;
        bool wet = false;
        for (float x = -AreaHalf; x <= AreaHalf; x += X5)
        {
            for (float z = -AreaHalf; z <= AreaHalf; z += Z5)
            {
                Vector3 q = c + new Vector3(x, 0f, z);
                float h = zs.GetGroundHeight(q);
                lo = Mathf.Min(lo, h);
                hi = Mathf.Max(hi, h);
                wet |= Floating.GetLiquidLevel(new Vector3(q.x, h, q.z)) - h > MaxWater;
            }
        }

        ModLog.Verbose(ctx, $"TestArena.Survey: lo={lo}, hi={hi}, wet={wet}");
        return (lo, hi, wet);
    }

    /// The 16 directions at ArenaMetres from the start, flattest dry 40 x 40 m area first.
    private static Vector3[] Rank(ModContext ctx, Vector3 start)
    {
        ZoneSystem zs = ZoneSystem.instance;
        var spots = new List<KeyValuePair<float, Vector3>>();
        for (int k = 0; k < K16; k++)
        {
            float a = k * Mathf.PI * 2f / 16f;
            Vector3 c = start + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ArenaMetres;
            if (zs == null)
            {
                spots.Add(new KeyValuePair<float, Vector3>(k, c));
                continue;
            }

            (float lo, float hi, bool wet) = Survey(ctx, zs, c);
            float score = hi - lo + (wet ? 1000f : 0f);
            ModLog.Verbose(ctx, $"TestArena: direction {k} uneven {(hi - lo).ToString("F1")} m, water {wet}");
            spots.Add(new KeyValuePair<float, Vector3>(score, new Vector3(c.x, zs.GetGroundHeight(c) + Plus0_2, c.z)));
        }

        return spots.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToArray();
    }
}
