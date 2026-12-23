// KyBleedRules.cs - pure part of KyBleed: how many ticks a bleeding has and when the next one is due.

using System;

namespace KydlCore.Core;

/// <summary>
///     The pure part of KyBleed (unit-tested): how many ticks a bleeding has, how long the effect lasts and when the
///     next tick is due.
/// </summary>
internal static class KyBleedRules
{
    /// <summary>Seconds between two ticks.</summary>
    internal const float TickSeconds = 1f;

    private const float HalfTick = 0.5f;
    private const int Steps = 16;
    private const float StepSeconds = 0.02f; // one step of the game's physics, in which effects are counted
    private const double LogSeconds = 2d;

    /// <summary>Expected outcome: one tick per second, at least one.</summary>
    internal static int Ticks(float seconds)
    {
        // Stryker disable once Equality,Arithmetic : a tick is one second, so times and divided by it are the same
        int ticks = seconds > TickSeconds ? (int)Math.Round(seconds / TickSeconds) : 1;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyBleedRules.Ticks: {seconds} s -> {ticks}");
        }

        return ticks;
    }

    /// <summary>
    ///     How long the effect stays on the target: half a tick longer than the last tick, so rounding never removes it
    ///     one frame before that tick.
    /// </summary>
    internal static float Lifetime(int ticks)
    {
        // Stryker disable once Arithmetic : a tick is one second, so times and divided by it are the same
        float lifetime = (ticks + HalfTick) * TickSeconds;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyBleedRules.Lifetime: {ticks} tick(s) -> {lifetime} s");
        }

        return lifetime;
    }

    /// <summary>
    ///     How much later the ticks of a bleeding come that is number <paramref name="startsBefore" /> of its frame.
    ///     Expected outcome: 0 for the first one, then one physics step more each, at most 0.3 seconds.
    /// </summary>
    internal static float StartDelay(int startsBefore)
    {
        float delay = startsBefore % Steps * StepSeconds;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyBleedRules.StartDelay({startsBefore}): returns {delay} s");
        }

        return delay;
    }

    /// <summary>
    ///     Counts the timer down by one frame. Expected outcome: true when a tick is due; the timer then already runs
    ///     to the next one, so a long frame does not shift the later ticks.
    /// </summary>
    internal static bool TickDue(ref float timer, float dt)
    {
        timer -= dt;
        bool due = timer <= 0f;
        if (due)
        {
            timer += TickSeconds;
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyBleedRules.TickDue", LogSeconds, $"KyBleedRules.TickDue: {due}, next in {timer} s");
        }

        return due;
    }
}
