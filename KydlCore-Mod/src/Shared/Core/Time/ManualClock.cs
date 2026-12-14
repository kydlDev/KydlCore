// ManualClock.cs - a clock that tests move by hand.

namespace KydlCore.Core;

/// <summary>A clock tests move by hand.</summary>
public sealed class ManualClock : IClock
{
    private const string LogManualClockManualClockStart0s = "ManualClock.ManualClock(): start=0s";

    /// A clock that starts at 0 s.
    public ManualClock() : this(0f)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose(LogManualClockManualClockStart0s);
        }
    }

    public ManualClock(float start)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose($"ManualClock.ManualClock(start={CoreLog.Shown(start)})");
        }

        Now = start;
    }

    public float Now { get; private set; }

    /// Moves the clock. Expected outcome: Now grew by `seconds` (negative values are ignored).
    public bool Advance(float seconds)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose($"ManualClock.Advance(seconds={CoreLog.Shown(seconds)})");
        }

        float before = Now;
        if (seconds > 0f)
        {
            Now += seconds;
        }

        {
            bool advance = Now >= before;
            if (CoreLog.On)
            {
                CoreLog.Verbose($"ManualClock.Advance: returns {CoreLog.Shown(advance)} (line 21)");
            }

            return advance;
        }
    }
}
