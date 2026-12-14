using System;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14). The time source behind <see cref="KyClock" />: a small version of the
///     .NET <c>TimeProvider</c> (that class only exists from .NET 8; the game runs on .NET Framework 4.8). Internal, so
///     no mod depends on it; the unit tests of KydlCore derive a fake from it.
/// </summary>
internal abstract class KyTimeProvider
{
    /// <summary>The system clock.</summary>
    internal static KyTimeProvider System { get; } = new SystemTimeProvider();

    /// <summary>Expected outcome: the current time as UTC (offset zero).</summary>
    internal abstract DateTimeOffset GetUtcNow();

    /// <summary>Expected outcome: the current time in the local time zone of this computer.</summary>
    internal virtual DateTimeOffset GetLocalNow()
    {
        DateTimeOffset utc = GetUtcNow();
        TimeSpan offset = TimeZoneInfo.Local.GetUtcOffset(utc);
        DateTimeOffset local = utc.ToOffset(offset);
        ModLog.Verbose($"KyTimeProvider.GetLocalNow: utc {utc:O} -> local {local:O}");
        return local;
    }

    // The real clock: the one place of KydlCore that reads the operating system's time.
    private sealed class SystemTimeProvider : KyTimeProvider
    {
        internal override DateTimeOffset GetUtcNow()
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            ModLog.Verbose($"KyTimeProvider.SystemTimeProvider.GetUtcNow: returns {now:O}");
            return now;
        }
    }
}
