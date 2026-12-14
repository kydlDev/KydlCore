using System;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14). The wall clock of every KydlDev mod: ask this class for the time,
///     never DateTime.Now / UtcNow directly (Sonar S6354), so the unit and integration tests of a mod can run on a fixed
///     time. Built on <see cref="KyTimeProvider" /> (a small internal version of .NET's TimeProvider; no type of it is part
///     of this API, so a mod references nothing but KydlCore).
/// </summary>
public static class KyClock
{
    private static KyTimeProvider _provider = KyTimeProvider.System;

    /// <summary>
    ///     The time source. Internal: the unit tests of KydlCore set a fake; a mod's tests use
    ///     <see cref="Set" />.
    /// </summary>
    internal static KyTimeProvider Provider
    {
        get => _provider;
        set
        {
            _provider = value ?? KyTimeProvider.System;
            ModLog.Verbose($"KyClock.Provider: now {_provider.GetType().Name}");
        }
    }

    /// <summary>Expected outcome: the current time as UTC (offset zero).</summary>
    public static DateTimeOffset UtcNow
    {
        get
        {
            DateTimeOffset now = _provider.GetUtcNow();
            ModLog.Verbose($"KyClock.UtcNow: returns {now:O}");
            return now;
        }
    }

    /// <summary>Expected outcome: the current time in the player's local time zone.</summary>
    public static DateTimeOffset Now
    {
        get
        {
            DateTimeOffset now = _provider.GetLocalNow();
            ModLog.Verbose($"KyClock.Now: returns {now:O}");
            return now;
        }
    }

    /// <summary>
    ///     For tests of a mod: the clock stands still at <paramref name="utc" /> until <see cref="Advance" /> or
    ///     <see cref="Reset" />. Expected outcome: UtcNow returns that time.
    /// </summary>
    public static void Set(DateTimeOffset utc)
    {
        Provider = new FixedTimeProvider(utc);
        ModLog.Verbose($"KyClock.Set: the clock stands at {utc:O}");
    }

    /// <summary>For tests of a mod: moves a clock set by <see cref="Set" /> on. Expected outcome: UtcNow is later.</summary>
    public static void Advance(TimeSpan by)
    {
        Set(_provider.GetUtcNow() + by);
        ModLog.Verbose($"KyClock.Advance: moved by {by}");
    }

    /// <summary>Back to the system clock. Expected outcome: UtcNow follows the real time again.</summary>
    public static void Reset()
    {
        Provider = KyTimeProvider.System;
        ModLog.Verbose("KyClock.Reset: the system clock is used again");
    }

    // A clock that stands still (Set); the UTC time is what it was set to, the local time follows the local zone.
    private sealed class FixedTimeProvider : KyTimeProvider
    {
        private readonly DateTimeOffset _utc;

        internal FixedTimeProvider(DateTimeOffset utc)
        {
            _utc = utc.ToUniversalTime();
        }

        internal override DateTimeOffset GetUtcNow()
        {
            return _utc;
        }
    }
}
