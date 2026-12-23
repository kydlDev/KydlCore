// KyBleedCounter.cs - Counts the ticks of one bleeding: never one too few, never one too many.

namespace KydlCore.Core;

/// <summary>
///     Counts the ticks of one bleeding: never one too few, never one too many, however long the frames are. Every
///     bleeding has its own counter.
/// </summary>
internal sealed class KyBleedCounter
{
    private const double LogSeconds = 2d;
    private float _timer;

    /// <summary>A bleeding that starts now.</summary>
    /// <param name="total">How many ticks it has.</param>
    /// <param name="delay">Seconds the first tick comes later (<see cref="KyBleedRules.StartDelay" />).</param>
    internal KyBleedCounter(int total, float delay)
    {
        Total = total;
        _timer = KyBleedRules.TickSeconds + delay;
        CoreLog.Every("KyBleedCounter.KyBleedCounter", LogSeconds, "KyBleedCounter: a bleeding starts");
    }

    /// <summary>How many ticks the bleeding has.</summary>
    internal int Total { get; }

    /// <summary>How many of them are done.</summary>
    internal int Done { get; private set; }

    /// <summary>True while there are ticks left.</summary>
    internal bool IsRunning => Done < Total;

    /// <summary>
    ///     One frame went by. Expected outcome: true when a tick is due now; it is counted already. After a frame of
    ///     several seconds the missed ticks come one per frame.
    /// </summary>
    internal bool Advance(float dt)
    {
        bool due = IsRunning && KyBleedRules.TickDue(ref _timer, dt);
        if (due)
        {
            Done++;
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyBleedCounter.Advance", LogSeconds, $"KyBleedCounter.Advance: {due}, {Done}/{Total}");
        }

        return due;
    }
}
