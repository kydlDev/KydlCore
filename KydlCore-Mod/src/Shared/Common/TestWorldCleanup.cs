// TestWorldCleanup.cs - The start-of-test cleanup of the TestLab world (user 2026-11-20, D-142; replaces the "killall + removedrops at

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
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
[SuppressMessage("Major Code Smell", "S3776:Cognitive Complexity of methods should not be too high",
    Justification =
        "Test-only hook: one lab scenario read top to bottom, called only by the TestLab; splitting it would scatter " +
        "the scenario")]
public static class TestWorldCleanup
{
    /// AppDomain key of the template snapshot (the ZDOIDs of every object that existed when the first test started).
    public static string TemplateKey { get; } = "Kydl.TestCleanup.Template";

    /// Removes what the earlier tests left near `spot`. Expected outcome: "cleanup: removed N (...)" - 0 on a clean
    /// arena; the first call only takes the snapshot of the template.
    public static string Run(ModContext ctx, Vector3 spot)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose(ctx, $"TestWorldCleanup.Run(spot={CoreLog.Shown(spot)})");
        }

        ZNetView[] views = Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None);
        AppDomain domain = AppDomain.CurrentDomain;
        if (!(domain.GetData(TemplateKey) is HashSet<ZDOID> template))
        {
            template = new HashSet<ZDOID>();
            foreach (ZNetView v in views)
            {
                if (v != null && v.IsValid())
                {
                    template.Add(v.GetZDO().m_uid);
                }
            }

            domain.SetData(TemplateKey, template);
            ModLog.Info(ctx,
                $"TestWorldCleanup: template snapshot of {template.Count} object(s) taken at the first test");
        }

        int[] removed = new int[6];
        foreach (ZNetView v in views)
        {
            if (v == null || !v.IsValid())
            {
                continue;
            }

            CleanupKind kind = KindOf(v.gameObject);
            if (kind == CleanupKind.Other)
            {
                continue;
            }

            Vector3 d = v.transform.position - spot;
            d.y = 0f;
            if (!TestCleanupRules.ShouldRemove(kind, template.Contains(v.GetZDO().m_uid), d.magnitude))
            {
                continue;
            }

            if (!v.IsOwner())
            {
                v.ClaimOwnership();
            }

            v.Destroy();
            removed[(int)kind]++;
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

        {
            string run = text;
            if (CoreLog.On)
            {
                ModLog.Verbose(ctx, $"TestWorldCleanup.Run: returns {CoreLog.Shown(run)} (line 49)");
            }

            return run;
        }
    }

    /// What a world object is (the local player and everything the cleanup never touches are Other).
    private static CleanupKind KindOf(GameObject go)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose($"TestWorldCleanup.KindOf(go={CoreLog.Shown(go)})");
        }

        CleanupKind kind = CleanupKind.Other;
        if (go.GetComponent<Player>() != null)
        {
            kind = CleanupKind.Other;
        }
        else if (go.GetComponent<ItemDrop>() != null)
        {
            kind = CleanupKind.Drop;
        }
        else if (go.GetComponent<Character>() != null)
        {
            kind = CleanupKind.Creature;
        }
        else if (go.GetComponent<TreeLog>() != null)
        {
            kind = CleanupKind.Log;
        }
        else if (go.GetComponent<Piece>() != null || go.GetComponent<TerrainModifier>() != null)
        {
            kind = CleanupKind.Piece; // a TerrainModifier keeps levelling the ground for as long as it exists
        }
        else if (go.GetComponent<Destructible>() != null &&
                 go.name.IndexOf("_stub", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            kind = CleanupKind.Stump;
        }
        else
        {
            // no other case needs anything here
        }

        {
            CleanupKind kindOf = kind;
            if (CoreLog.On)
            {
                CoreLog.Verbose($"TestWorldCleanup.KindOf: returns {CoreLog.Shown(kindOf)} (line 62)");
            }

            return kindOf;
        }
    }
}
