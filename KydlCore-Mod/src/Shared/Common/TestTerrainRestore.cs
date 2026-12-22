// TestTerrainRestore.cs - Puts the arena's ground back to the template (user 2026-11-20, D-142, "Template as loaded"):
// the first time a

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KydlCore.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KydlCore.Common;

/// <summary>
///     Puts the arena's ground back to the template (user 2026-11-20, D-142, "Template as loaded"): the first time a
///     terrain compiler of the lab world is seen its saved terrain data (ZDO TCData: every raise / lower / level /
///     paint operation so far) is copied; each later test start writes that copy back, so craters and levelling of
///     earlier tests are gone and the template's own levelling stays. Called by <see cref="TestWorldCleanup.Run" />.
///     Game code (compiled into every mod; only test hooks call it).
/// </summary>
public static class TestTerrainRestore
{
    private static readonly AccessTools.FieldRef<TerrainComp, ZNetView> NView =
        AccessTools.FieldRefAccess<TerrainComp, ZNetView>("m_nview");

    private static readonly MethodInfo SaveMethod = AccessTools.Method(typeof(TerrainComp), "Save");
    private static readonly MethodInfo CheckLoadMethod = AccessTools.Method(typeof(TerrainComp), "CheckLoad");

    /// <summary>
    ///     AppDomain key of the copy (zone of the terrain compiler, <see cref="TestCleanupRules.TerrainKey" /> -> its
    ///     TCData bytes), shared by all mods of the session. Keyed by zone, not ZDOID: a relog gives every ZDO a new
    ///     id, and the ZDOID-keyed copy wrote one zone's levelling into another (GunPowdered 20261124-001640: hills,
    ///     holes, floating slabs, torn terrain edges). Zones do not move, so the copy stays right across a relog.
    /// </summary>
    public static string ZoneSnapshotKey { get; } = "Kydl.TestCleanup.TerrainByZone";

    /// Copies the terrain data of every terrain compiler near `spot` that has no copy yet, then restores the ones that
    /// changed since. Returns how many were restored.
    public static int Run(ModContext ctx, Vector3 spot)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(ctx, $"TestTerrainRestore.Run(spot={CoreLog.Shown(spot)})");
        }

        AppDomain domain = AppDomain.CurrentDomain;
        if (!(domain.GetData(ZoneSnapshotKey) is Dictionary<(int X, int Z), byte[]> copy))
        {
            copy = new Dictionary<(int X, int Z), byte[]>();
            domain.SetData(ZoneSnapshotKey, copy);
        }

        int restored = 0;
        foreach (TerrainComp comp in Object.FindObjectsByType<TerrainComp>(FindObjectsSortMode.None))
        {
            restored += Visit(ctx, comp, spot, copy) ? 1 : 0;
        }

        if (restored > 0)
        {
            // CheckLoad only queues the heightmap rebuild; until it ran, the next test step read the ground from the
            // old mesh (GunPowdered a18persist1: the ground read 10 m too low, a rock went in underground). Rebuild now
            // and sync the colliders, so the ground is right when Run returns.
            Heightmap.ForceGenerateAll();
            Physics.SyncTransforms();
            ModLog.Info(ctx,
                $"TestTerrainRestore: {restored} terrain area(s) put back to the template - heightmaps rebuilt, " +
                $"colliders synced");
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose(ctx, $"TestTerrainRestore.Run: returns {CoreLog.Shown(restored)}");
        }

        return restored;
    }

    private static bool InRange(TerrainComp comp, Vector3 spot)
    {
        Vector3 d = comp.transform.position - spot;
        d.y = 0f;
        bool near = d.magnitude <= TestCleanupRules.RangeMetres + TestCleanupRules.ZoneMetres;
        ModLog.Verbose($"TestTerrainRestore.InRange: returns {near}");
        return near;
    }

    // one compiler: take its copy the first time, put the copy back when its data changed since. True when it was put
    // back.
    private static bool Visit(ModContext ctx, TerrainComp comp, Vector3 spot, Dictionary<(int X, int Z), byte[]> copy)
    {
        ZNetView nview = NView(comp);
        bool restored = false;
        if (nview != null && nview.IsValid() && InRange(comp, spot))
        {
            if (!nview.IsOwner())
            {
                nview.ClaimOwnership();
            }

            Vector3 at = comp.transform.position;
            (int X, int Z)
                zone = TestCleanupRules.TerrainKey(at.x,
                    at.z); // the zone, not the ZDOID: a relog gives the compiler a new id, its zone stays
            restored = copy.TryGetValue(zone, out byte[] first)
                ? Compare(ctx, comp, nview, zone, first)
                : TakeCopy(ctx, comp, nview, zone, copy);
        }

        ModLog.Verbose(ctx, $"TestTerrainRestore.Visit: returns {restored}");
        return restored;
    }

    private static bool TakeCopy(ModContext ctx, TerrainComp comp, ZNetView nview, (int X, int Z) zone,
        Dictionary<(int X, int Z), byte[]> copy)
    {
        SaveMethod?.Invoke(comp,
            new object[] { false }); // an untouched compiler has no data yet: Save writes the pristine state
        copy[zone] = nview.GetZDO().GetByteArray(ZDOVars.s_TCData);
        ModLog.Verbose(ctx,
            $"TestTerrainRestore: copy taken - zone={zone.X},{zone.Z}, at={comp.transform.position.ToString("F0")}, " +
            $"bytes={(copy[zone] == null ? 0 : copy[zone].Length)}, zdo={nview.GetZDO().m_uid}");
        return false;
    }

    private static bool Compare(ModContext ctx, TerrainComp comp, ZNetView nview, (int X, int Z) zone, byte[] first)
    {
        Vector3 at = comp.transform.position;
        byte[] nowBytes = nview.GetZDO().GetByteArray(ZDOVars.s_TCData);
        ModLog.Verbose(ctx,
            $"TestTerrainRestore: compare - zone={zone.X},{zone.Z}, at={at.ToString("F0")}, " +
            $"copy={(first == null ? -1 : first.Length)} bytes, " +
            $"now={(nowBytes == null ? -1 : nowBytes.Length)} bytes, " +
            $"revision={nview.GetZDO().DataRevision}, zdo={nview.GetZDO().m_uid}");
        bool changed = first != null && TestCleanupRules.TerrainChanged(first, nowBytes);
        if (changed)
        {
            nview.GetZDO().Set(ZDOVars.s_TCData, first);
            CheckLoadMethod?.Invoke(comp, null);
            ModLog.Info(ctx,
                $"TestTerrainRestore: put back - zone={zone.X},{zone.Z}, at={at.ToString("F0")}, bytes={first.Length}");
        }

        ModLog.Verbose(ctx, $"TestTerrainRestore.Compare: returns {changed}");
        return changed;
    }
}
