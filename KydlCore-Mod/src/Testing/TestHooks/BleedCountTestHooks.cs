// BleedCountTestHooks.cs - Hooks for the lab test that counts the ticks of many bleedings one by one.

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     Makes every creature around the player bleed in the same frame and counts, frame by frame, how often each one
///     loses health and how much: a bleeding has exactly its number of ticks, not one less and not one more.
/// </summary>
internal static class BleedCountTestHooks
{
    private const float SearchMetres = 60f;
    private const float Health = 500f;
    private const float TickDamage = 10f;
    private const float SmallestLoss = 1f; // a creature heals a little now and then, a tick is much more
    private const int MillisecondsPerSecond = 1000;
    private const double LogSeconds = 2d;

    private static readonly List<Count> Counts = new();
    private static KyBleed _effect;
    private static bool _watching;

    /// <summary>
    ///     Starts a bleeding with that many ticks on every creature near the player, all in this frame. Returns
    ///     "bleeding N of N".
    /// </summary>
    [TestHook("kc.bleedStart")]
    private static string BleedStart(int ticks)
    {
        Player player = Player.m_localPlayer;
        Counts.Clear();
        Counts.AddRange(Character.GetAllCharacters()
            .Where(c => !c.IsPlayer() && !c.IsDead() &&
                        Vector3.Distance(c.transform.position, player.transform.position) < SearchMetres)
            .Select(c => new Count(c)));
        _effect = KyBleed.Create("SE_KydlCoreLab_Bleed", TickDamage, ticks);
        foreach (Count count in Counts)
        {
            count.Who.SetMaxHealth(Health);
            count.Who.SetHealth(Health);
            count.Last = count.Who.GetHealth();
            count.Who.GetSEMan().AddStatusEffect(_effect);
        }

        if (!_watching)
        {
            _watching = true;
            player.StartCoroutine(Watch());
        }

        string result = $"bleeding {Bleeding()} of {Counts.Count}";
        ModLog.Info($"BleedCountTestHooks.BleedStart({ticks}): returns {result}");
        return result;
    }

    /// <summary>
    ///     Hits all of them with the same bleeding again. Returns "started again 0": the first one goes on.
    /// </summary>
    [TestHook("kc.bleedAgain")]
    private static string BleedAgain()
    {
        int again = Counts.Count(c => c.Who != null && c.Who.GetSEMan().AddStatusEffect(_effect, true) != null);
        string result = $"started again {again}";
        ModLog.Info($"BleedCountTestHooks.BleedAgain: returns {result}");
        return result;
    }

    /// <summary>The game stands still for that many seconds, as with a big stutter. Returns "stood still".</summary>
    [TestHook("kc.bleedFreeze")]
    private static string BleedFreeze(float seconds)
    {
        Thread.Sleep((int)(seconds * MillisecondsPerSecond));
        ModLog.Info($"BleedCountTestHooks.BleedFreeze: the game stood still for {seconds} s");
        return "stood still";
    }

    /// <summary>
    ///     What was counted: "creatures N, ticks 5..5, lost 50..50, bleeding 0" (the fewest and the most ticks and
    ///     health lost of one creature).
    /// </summary>
    [TestHook("kc.bleedResult")]
    private static string BleedResult()
    {
        string result = Counts.Count == 0
            ? "no creatures"
            : $"creatures {Counts.Count}, ticks {Counts.Min(c => c.Ticks)}..{Counts.Max(c => c.Ticks)}, lost " +
              $"{Text(Counts.Min(c => c.Lost))}..{Text(Counts.Max(c => c.Lost))}, bleeding {Bleeding()}";
        ModLog.Info($"BleedCountTestHooks.BleedResult: returns {result}");
        return result;
    }

    /// <summary>Stops counting. Returns "clean".</summary>
    [TestHook("kc.bleedClean")]
    private static string BleedClean()
    {
        _watching = false;
        Counts.Clear();
        ModLog.Verbose("BleedCountTestHooks.BleedClean: returns clean");
        return "clean";
    }

    private static IEnumerator Watch()
    {
        while (_watching)
        {
            foreach (Count count in Counts.Where(c => c.Who != null))
            {
                count.Look();
            }

            if (CoreLog.IsOn())
            {
                ModLog.Every("BleedCountTestHooks.Watch", LogSeconds,
                    $"BleedCountTestHooks.Watch: {Counts.Count} creature(s), {Counts.Sum(c => c.Ticks)} tick(s)");
            }

            yield return null;
        }
    }

    private static int Bleeding()
    {
        int bleeding = Counts.Count(c => c.Who != null && KyBleed.RunningOn(c.Who) != null);
        ModLog.Verbose($"BleedCountTestHooks.Bleeding: returns {bleeding}");
        return bleeding;
    }

    private static string Text(float number)
    {
        string text = number.ToString("0", CultureInfo.InvariantCulture);
        ModLog.Verbose($"BleedCountTestHooks.Text: returns {text}");
        return text;
    }

    /// <summary>One creature and what it lost so far.</summary>
    private sealed class Count
    {
        internal Count(Character who)
        {
            Who = who;
            ModLog.Verbose($"BleedCountTestHooks.Count: {who.name}");
        }

        internal Character Who { get; }
        internal float Last { get; set; }
        internal int Ticks { get; private set; }
        internal float Lost { get; private set; }

        internal void Look()
        {
            float now = Who.GetHealth();
            float loss = Last - now;
            bool tick = loss > SmallestLoss;
            if (tick)
            {
                Ticks++;
                Lost += loss;
                ModLog.Verbose($"BleedCountTestHooks.Look: {Who.name} lost {loss}, {Ticks} tick(s)");
            }

            Last = now;
        }
    }
}
