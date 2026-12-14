// KyClock.cs - SHARED (KydlCore 1.3.0, user 2026-12-14)

using System;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14). The wall clock of every KydlDev mod: ask this class for the time,
///     never DateTime.Now / UtcNow directly (Sonar S6354), so the unit and integration tests of a mod can run on a fixed
///     time. Built on .NET's <c>TimeProvider</c> (NuGet package Microsoft.Bcl.TimeProvider, embedded into KydlCore.dll;
///     no type of it is part of this API, so a mod references nothing but KydlCore).
/// </summary>
public static class KyClock
{
    private const string LogKyClockResetTheSystemClock = "KyClock.Reset: the system clock is used again";

    private static TimeProvider _provider;

    // The embedded library must be known to the runtime before any method that names TimeProvider is compiled.
    static KyClock()
    {
        ModLog.Verbose("KyClock: the embedded TimeProvider library is registered");
        EmbeddedAssemblies.Register();
    }

    /// <summary>
    ///     The time source. Internal: the unit tests of KydlCore set a fake; a mod's tests use
    ///     <see cref="Set" />.
    /// </summary>
    internal static TimeProvider Provider
    {
        get => _provider ?? TimeProvider.System;
        set
        {
            _provider = value ?? TimeProvider.System;
            ModLog.Verbose($"KyClock.Provider: now {_provider.GetType().Name}");
        }
    }

    /// <summary>Expected outcome: the current time as UTC (offset zero).</summary>
    public static DateTimeOffset UtcNow
    {
        get
        {
            DateTimeOffset now = Provider.GetUtcNow();
            ModLog.Verbose($"KyClock.UtcNow: returns {now:O}");
            return now;
        }
    }

    /// <summary>Expected outcome: the current time in the player's local time zone.</summary>
    public static DateTimeOffset Now
    {
        get
        {
            DateTimeOffset now = Provider.GetLocalNow();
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
        Set(Provider.GetUtcNow() + by);
        ModLog.Verbose($"KyClock.Advance: moved by {by}");
    }

    /// <summary>Back to the system clock. Expected outcome: UtcNow follows the real time again.</summary>
    public static void Reset()
    {
        Provider = TimeProvider.System;
        ModLog.Verbose(LogKyClockResetTheSystemClock);
    }

    // A clock that stands still (Set); the UTC time is what it was set to, the local time follows the local zone.
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utc;

        internal FixedTimeProvider(DateTimeOffset utc)
        {
            ModLog.Verbose($"KyClock.FixedTimeProvider: stands at {utc:O}");
            _utc = utc.ToUniversalTime();
        }

        public override DateTimeOffset GetUtcNow()
        {
            ModLog.Verbose($"KyClock.FixedTimeProvider.GetUtcNow: returns {_utc:O}");
            return _utc;
        }
    }
}
