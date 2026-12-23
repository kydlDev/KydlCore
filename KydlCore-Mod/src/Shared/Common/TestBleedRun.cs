// TestBleedRun.cs - Test helper: many creatures bleed to death at once, what does a frame cost?

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     Test helper (KydlCore 1.3.0, D-189: was a copy in RidingCrop and WhipItUp). Hits every creature around the
///     player with a real hit of a weapon and lets the bleeding (KyBleed) kill them. Without bleeding, the comparison,
///     the same hits come without the effect and plain damage kills them. A mod keeps one in its test hooks.
/// </summary>
public sealed class TestBleedRun
{
    private const float SearchMetres = 60f;
    private const float PhaseSeconds = 5f;
    private const float TicksToLive = 3.5f; // the fourth tick kills
    private const float BleedSeconds = 3.8f; // up to just before the fourth tick
    private const float DeathSeconds = 3f;
    private const float MillisecondsPerSecond = 1000f;
    private const double LogSeconds = 2d;

    private const int PhaseBefore = 0;
    private const int PhaseBleeding = 1;
    private const int PhaseDying = 2;
    private const int PhaseAfter = 3;

    private static readonly string[] PhaseNames = { "before", "bleeding", "dying", "after" };
    private readonly List<float>[] _frames = { new(), new(), new(), new() };
    private readonly ModContext _log;
    private int _bleeding;
    private List<Character> _creatures = new();
    private int _hit;
    private bool _running;

    /// <summary>One for the calling mod.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public TestBleedRun()
    {
        _log = ModContexts.For(Assembly.GetCallingAssembly());
        ModLog.Verbose(_log, $"TestBleedRun: made for {_log.Name}");
    }

    /// <summary>
    ///     Starts the test on every creature near the player. Expected outcome: "started with N creature(s)".
    /// </summary>
    public string Start(string weapon, bool bleed)
    {
        Player player = Player.m_localPlayer;
        ItemDrop drop = ObjectDB.instance.GetItemPrefab(weapon)?.GetComponent<ItemDrop>();
        string text = "Failed: player, weapon or already running";
        if (!_running && player != null && drop != null)
        {
            _creatures = Around(player.transform.position);
            foreach (List<float> frames in _frames)
            {
                frames.Clear();
            }

            _running = true;
            player.StartCoroutine(Run(player, drop.m_itemData, bleed));
            text = $"started with {_creatures.Count} creature(s)";
        }

        ModLog.Info(_log, "TestBleedRun: " + text);
        return text;
    }

    /// <summary>Is the test over?</summary>
    public bool Done()
    {
        bool done = !_running && _frames[_frames.Length - 1].Count > 0;
        ModLog.Verbose(_log, $"TestBleedRun.Done: returns {done}");
        return done;
    }

    /// <summary>How many creatures had a bleeding right after the hits.</summary>
    public int Bleeding()
    {
        ModLog.Info(_log, $"TestBleedRun: {_bleeding} of {_hit} creature(s) were bleeding");
        return _bleeding;
    }

    /// <summary>How many of them are still alive.</summary>
    public int Alive()
    {
        int alive = Living().Count;
        ModLog.Info(_log, $"TestBleedRun: {alive} of {_hit} creature(s) alive");
        return alive;
    }

    /// <summary>Mean, 99 % and longest frame of every phase in milliseconds.</summary>
    public string Result()
    {
        string text = string.Join("; ", _frames.Select((frames, i) => PhaseNames[i] + " " + Describe(frames)));
        ModLog.Info(_log, $"TestBleedRun result, {_hit} creature(s), {_bleeding} bleeding, frame ms: {text}");
        return text;
    }

    private static List<Character> Around(Vector3 centre)
    {
        var around = Character.GetAllCharacters()
            .Where(c => !c.IsPlayer() && !c.IsDead() && Vector3.Distance(c.transform.position, centre) < SearchMetres)
            .ToList();
        ModLog.Verbose($"TestBleedRun.Around: returns {around.Count} creature(s)");
        return around;
    }

    private IEnumerator Run(Player player, ItemDrop.ItemData weapon, bool bleed)
    {
        yield return Watch(PhaseBefore, PhaseSeconds);
        StatusEffect effect = weapon.m_shared.m_attackStatusEffect;
        float tick = effect is KyBleed ky ? ky.DamagePerTick : 1f;
        _hit = HitAll(player, _ => weapon.GetDamage(), bleed && effect != null ? effect.NameHash() : 0);
        yield return null;
        _bleeding = _creatures.Count(c => KyBleed.RunningOn(c) != null);
        Living().ForEach(creature => creature.SetHealth(TicksToLive * tick));
        yield return Watch(PhaseBleeding, BleedSeconds);
        if (!bleed)
        {
            HitAll(player, creature => new HitData.DamageTypes { m_damage = creature.GetMaxHealth() }, 0);
        }

        yield return Watch(PhaseDying, DeathSeconds);
        yield return Watch(PhaseAfter, PhaseSeconds);
        _running = false;
        ModLog.Info(_log, $"TestBleedRun: over, bleed {bleed}");
    }

    private List<Character> Living()
    {
        var living = _creatures.Where(c => c != null && !c.IsDead()).ToList();
        ModLog.Verbose(_log, $"TestBleedRun.Living: returns {living.Count} creature(s)");
        return living;
    }

    private int HitAll(Player player, Func<Character, HitData.DamageTypes> damage, int effect)
    {
        List<Character> living = Living();
        living.ForEach(creature => Hit(player, creature, damage(creature), effect));
        ModLog.Info(_log, $"TestBleedRun: hit {living.Count} creature(s), effect {effect}");
        return living.Count;
    }

    private static void Hit(Player player, Character creature, HitData.DamageTypes damage, int effect)
    {
        var hit = new HitData
        {
            m_damage = damage,
            m_point = creature.GetCenterPoint(),
            m_dir = player.transform.forward,
            m_statusEffectHash = effect
        };
        hit.SetAttacker(player);
        creature.Damage(hit);
        ModLog.Verbose($"TestBleedRun.Hit: {creature.name}, effect {effect}");
    }

    private IEnumerator Watch(int phase, float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end)
        {
            yield return null;
            _frames[phase].Add(Time.unscaledDeltaTime * MillisecondsPerSecond);
            if (CoreLog.IsOn())
            {
                ModLog.Every("TestBleedRun.Watch", LogSeconds, $"TestBleedRun.Watch: {PhaseNames[phase]}");
            }
        }
    }

    private static string Describe(List<float> frames)
    {
        const float oneInHundred = 0.99f;
        var sorted = frames.OrderBy(f => f).ToList();
        string text = "no frames";
        if (sorted.Count > 0)
        {
            text = string.Format(CultureInfo.InvariantCulture, "{0:0.00} (99 % {1:0.0}, longest {2:0.0})",
                sorted.Average(), sorted[(int)((sorted.Count - 1) * oneInHundred)], sorted[sorted.Count - 1]);
        }

        ModLog.Verbose($"TestBleedRun.Describe: returns {text}");
        return text;
    }
}
