// CoreLog.cs - debug logging for KydlCore's pure code, connected to ModLog in game.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using ShownText = KydlCore.Ui.ShownText;

namespace KydlCore.Core;

/// <summary>
///     Debug logging for KydlCore's pure code (Shared/Core and the features' Domain / Application / Execution):
///     PROJECT_RULES 8 "every method logs" (user 2026-11-20). The pure code is also compiled into the unit tests of
///     KydlCore and of every mod (they link Shared/Core), which run without the game, BepInEx or ModLog, so it cannot
///     call ModLog itself. KydlCore's Plugin.Awake connects this to ModLog (Sink / DebugOn); anywhere else nothing is
///     connected and every call does nothing. Internal on purpose: each assembly that compiles Shared/Core gets its own
///     copy and no public API changes.
/// </summary>
internal static class CoreLog
{
    private const double Times1000 = 1000d;
    private const int Count4000 = 4000;

    /// <summary>Seconds between two lines of a log call that fires every frame or tick (short).</summary>
    internal const double Brief = 2d;

    /// <summary>Seconds between two lines of a log call that fires every frame or tick (normal).</summary>
    internal const double Normal = 5d;

    /// <summary>Seconds between two lines of a log call that fires every frame or tick (slow).</summary>
    internal const double Slow = 10d;

    private static readonly Dictionary<string, long> LastWritten = new();
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static readonly Dictionary<string, long> DueLast = new();

    /// <summary>Where the lines go (ModLog.Verbose in KydlCore; null elsewhere).</summary>
    internal static Action<string> Sink { get; set; }

    /// <summary>Whether debug logging is on (KydlCore's [DebugLog] switch; null = off).</summary>
    internal static Func<bool> DebugOn { get; set; }

    /// <summary>
    ///     True when a line would be written: callers check it before building the text, so nothing is paid with debug
    ///     logging off.
    /// </summary>
    internal static bool On => Sink != null && DebugOn != null && DebugOn();

    /// <summary>
    ///     Same as <see cref="On" /> as a method, so Stryker's ignore-methods can leave the log guards of the tested
    ///     rules alone (KydlCore 1.1.2, G14).
    /// </summary>
    internal static bool IsOn()
    {
        return On;
    }

    /// <summary>Writes the line when debug logging is on.</summary>
    internal static void Verbose(string entry)
    {
        if (On)
        {
            Sink(entry);
        }
    }

    /// <summary>
    ///     Writes the line at most once per <paramref name="seconds" /> for this key (code that runs every frame).
    ///     Expected outcome: true when written.
    /// </summary>
    internal static bool Every(string key, double seconds, string entry)
    {
        if (!On)
        {
            return false;
        }

        long now = Clock.ElapsedMilliseconds;
        lock (LastWritten)
        {
            if (LastWritten.TryGetValue(key, out long last) && now - last < seconds * Times1000)
            {
                return false;
            }

            LastWritten[key] = now;
        }

        Sink(entry);
        return true;
    }

    /// <summary>
    ///     The guard for a log line in per-frame code (GunPowdered D-147, user 2026-11-21: stutter; PROJECT_RULES 38):
    ///     true at most once per <paramref name="seconds" /> per key and only with debug logging on - the caller builds
    ///     the text and calls ModLog / CoreLog only then (no text, no stack walk every frame). Its own table, so the
    ///     Every call it guards still writes. Expected outcome: true when due.
    /// </summary>
    internal static bool Due(string key, double seconds)
    {
        if (!On)
        {
            return false;
        }

        long now = Clock.ElapsedMilliseconds;
        lock (DueLast)
        {
            if (DueLast.TryGetValue(key, out long last) && now - last < seconds * Times1000)
            {
                return false;
            }

            if (DueLast.Count > Count4000)
            {
                DueLast.Clear();
            }

            DueLast[key] = now;
        }

        return true;
    }

    /// <summary>
    ///     A value as one short log text: line breaks become " | ", at most 160 characters (then "... (N chars)"), and
    ///     "CHECK OFF" is written "CHECK_OFF" - a logged value (a flight recorder dump, a log line passed on) must not
    ///     count as a real failed check (rule log check common.no-check-off).
    /// </summary>
    internal static string Shown(object value)
    {
        return ShownText.Of(value);
        // one body, in the kit (Shared/Ui is copied into the Unity projects, so the views can use it too)
    }
}
