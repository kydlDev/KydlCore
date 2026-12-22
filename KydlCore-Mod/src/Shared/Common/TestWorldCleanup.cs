// TestWorldCleanup.cs - The start-of-test cleanup of the TestLab world (user 2026-11-20, D-142; replaces the "killall +
// removedrops at

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KydlCore.Common;

/// <summary>
///     The start-of-test cleanup of the TestLab world (user 2026-11-20, D-142; replaces the "killall + removedrops at
///     the end of every test" rule of 2026-11-18, which left tree trunks, stumps, barrels and loose items on the
///     arena). <see cref="TestArena.MovePlayer" /> - the first step of every test of every mod - calls
///     <see cref="Run" />: dropped items and creatures within <see cref="TestCleanupRules.RangeMetres" /> of the test
///     spot go, and so does every log, stump and built piece that was not in the world when the FIRST test of the
///     session started (that snapshot is the template; it is shared by all mods through the AppDomain). The decision is
///     TestCleanupRules (unit-tested); this class only reads the game and removes. Game code (compiled into every mod;
///     only test hooks call it).
/// </summary>
public static class TestWorldCleanup
{
    /// AppDomain key of the template snapshot (the ZDOIDs of every object that existed when the first test started).
    public static string TemplateKey { get; } = "Kydl.TestCleanup.Template";

    /// Removes what the earlier tests left near `spot`. Expected outcome: "cleanup: removed N (...)" - 0 on a clean
    /// arena; the first call only takes the snapshot of the template.
    public static string Run(ModContext ctx, Vector3 spot)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(ctx, $"TestWorldCleanup.Run(spot={CoreLog.Shown(spot)})");
        }

        ZNetView[] views = Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None);
        HashSet<ZDOID> template = TemplateOf(ctx, views);
        int[] removed = new int[6];
        foreach (ZNetView v in views)
        {
            CleanupKind kind = v == null || !v.IsValid() ? CleanupKind.Other : KindOf(v.gameObject);
            if (kind != CleanupKind.Other && IsLeftOver(v, kind, template, spot))
            {
                if (!v.IsOwner())
                {
                    v.ClaimOwnership();
                }

                v.Destroy();
                removed[(int)kind]++;
            }
        }

        int total = removed[1] + removed[2] + removed[3] + removed[4] + removed[5];
        string text = "cleanup: removed " + total + " (drops " + removed[(int)CleanupKind.Drop] + ", creatures " +
                      removed[(int)CleanupKind.Creature] + ", logs " + removed[(int)CleanupKind.Log]
                      + ", stumps " + removed[(int)CleanupKind.Stump] + ", pieces " + removed[(int)CleanupKind.Piece] +
                      ")";
        text += $", terrain {TestTerrainRestore.Run(ctx, spot)} restored";
        if (total > 0)
        {
            ModLog.Info(ctx, $"TestWorldCleanup: {text}");
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose(ctx, $"TestWorldCleanup.Run: returns {CoreLog.Shown(text)}");
        }

        return text;
    }

    private static HashSet<ZDOID> TemplateOf(ModContext ctx, ZNetView[] views)
    {
        AppDomain domain = AppDomain.CurrentDomain;
        if (domain.GetData(TemplateKey) is HashSet<ZDOID> known)
        {
            ModLog.Verbose(ctx, $"TestWorldCleanup.TemplateOf: returns the snapshot of {known.Count} object(s)");
            return known;
        }

        var template = new HashSet<ZDOID>();
        foreach (ZNetView v in views.Where(x => x != null && x.IsValid()))
        {
            template.Add(v.GetZDO().m_uid);
        }

        domain.SetData(TemplateKey, template);
        ModLog.Info(ctx, $"TestWorldCleanup: template snapshot of {template.Count} object(s) taken at the first test");
        return template;
    }

    private static bool IsLeftOver(ZNetView v, CleanupKind kind, HashSet<ZDOID> template, Vector3 spot)
    {
        Vector3 d = v.transform.position - spot;
        d.y = 0f;
        bool leftOver = TestCleanupRules.ShouldRemove(kind, template.Contains(v.GetZDO().m_uid), d.magnitude);
        ModLog.Verbose($"TestWorldCleanup.IsLeftOver: returns {leftOver}");
        return leftOver;
    }

    /// What a world object is (the local player and everything the cleanup never touches are Other).
    private static CleanupKind KindOf(GameObject go)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"TestWorldCleanup.KindOf(go={CoreLog.Shown(go)})");
        }

        CleanupKind kind = KindByComponent(go);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"TestWorldCleanup.KindOf: returns {CoreLog.Shown(kind)}");
        }

        return kind;
    }

    private static CleanupKind KindByComponent(GameObject go)
    {
        bool isStump = go.GetComponent<Destructible>() != null &&
                       go.name.IndexOf("_stub", StringComparison.OrdinalIgnoreCase) >= 0;
        bool isPiece =
            go.GetComponent<Piece>() != null ||
            go.GetComponent<TerrainModifier>() !=
            null; // a TerrainModifier keeps levelling the ground for as long as it exists
        (bool Matches, CleanupKind Kind)[] order =
        {
            (go.GetComponent<Player>() != null, CleanupKind.Other),
            (go.GetComponent<ItemDrop>() != null, CleanupKind.Drop),
            (go.GetComponent<Character>() != null, CleanupKind.Creature),
            (go.GetComponent<TreeLog>() != null, CleanupKind.Log),
            (isPiece, CleanupKind.Piece),
            (isStump, CleanupKind.Stump)
        };
        CleanupKind kind = order.FirstOrDefault(x => x.Matches).Kind;
        ModLog.Verbose($"TestWorldCleanup.KindByComponent: returns {kind}");
        return kind;
    }
}
