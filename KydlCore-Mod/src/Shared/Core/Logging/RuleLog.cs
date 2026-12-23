// RuleLog.cs - Debug lines of a mod's pure code; one source for every mod, compiled into each mod's own DLL.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using ShownText = KydlCore.Ui.ShownText;

namespace KydlCore.Core;

/// <summary>
///     Debug logging for a mod's pure code (its Core and the Domain of its features): PROJECT_RULES 8 "every method
///     logs". The pure code also runs in the unit tests, without the game, BepInEx or KydlCore.dll, so it cannot call
///     ModLog itself. Plugin.Awake connects this to ModLog (<see cref="Connect" />); in the tests nothing is connected
///     and every call does nothing. Internal on purpose: Kydl.Mod.props compiles this one file into every mod, so each
///     mod has its own switch, its lines carry its own name, and a call costs no search for the calling mod.
/// </summary>
internal static class RuleLog
{
    /// <summary>Seconds between two status lines of one key: the usual pace of per-call and per-frame lines.</summary>
    internal const double StatusSeconds = 2d;

    /// <summary>Same pace as <see cref="StatusSeconds" />, for code that runs every frame.</summary>
    internal const double HotSeconds = 2d;

    /// <summary>Seconds between two lines with many details.</summary>
    internal const double DetailSeconds = 5d;

    /// <summary>Seconds between two lines about a movement the player watches.</summary>
    internal const double FrameSeconds = 0.5d;

    /// <summary>Seconds between two lines about a fast movement.</summary>
    internal const double FastFrameSeconds = 0.25d;

    /// <summary>Metres to centimetres, for lengths in a log line.</summary>
    internal const float CentimetresPerMetre = 100f;

    private const double MillisecondsPerSecond = 1000d;

    // keys can hold an object's name: the tables start again before they grow without end
    private const int MostKeys = 4000;

    private static readonly Dictionary<string, long> LastWritten = new();
    private static readonly Dictionary<string, long> LastTaken = new();
    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    /// <summary>Where the lines go (ModLog.Verbose in the game; null in the unit tests).</summary>
    internal static Action<string> Sink { get; set; }

    /// <summary>Whether debug logging is on ([DebugLog] Enable in the game; null = off).</summary>
    internal static Func<bool> DebugOn { get; set; }

    /// <summary>
    ///     True when a line would be written: callers check it before building the text, so a game with debug logging
    ///     off pays nothing.
    /// </summary>
    internal static bool On => Sink != null && DebugOn != null && DebugOn();

    /// <summary>
    ///     Same as <see cref="On" /> as a method call, so mutation testing can leave the log guard out (quality.json
    ///     ignoreMethods: Stryker skips method calls, not properties).
    /// </summary>
    internal static bool IsOn()
    {
        return On;
    }

    /// <summary>Connects the lines to the mod's log. Expected outcome: true when both are set.</summary>
    internal static bool Connect(Action<string> sink, Func<bool> debugOn)
    {
        Sink = sink;
        DebugOn = debugOn;
        return Sink != null && DebugOn != null;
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
    ///     Would <see cref="Every" /> write a line for this key now? Nothing is recorded: per-frame code asks first and
    ///     builds the text only then (PROJECT_RULES 38). Expected outcome: true until Every wrote the key.
    /// </summary>
    internal static bool Due(string key, double seconds)
    {
        return On && IsOpen(LastWritten, key, seconds);
    }

    /// <summary>
    ///     Like <see cref="Due" />, but the answer uses the interval up: for a guard around lines that are not written
    ///     with <see cref="Every" /> (Verbose, ModLog). It has a table of its own, so an Every with the same key still
    ///     writes. Expected outcome: true at most once per <paramref name="seconds" /> for this key.
    /// </summary>
    internal static bool Take(string key, double seconds)
    {
        return On && TakeSlot(LastTaken, key, seconds);
    }

    /// <summary>
    ///     Writes the line at most once per <paramref name="seconds" /> for this key (code that runs every frame).
    ///     Expected outcome: true when written.
    /// </summary>
    internal static bool Every(string key, double seconds, string entry)
    {
        bool written = On && TakeSlot(LastWritten, key, seconds);
        if (written)
        {
            Sink(entry);
        }

        return written;
    }

    /// <summary>
    ///     The answer of a method, written at most once per <see cref="StatusSeconds" /> for this key, and given back:
    ///     <c>return RuleLog.Decision("Rules.Pick", number);</c>. No text is built while the line is not due.
    /// </summary>
    internal static T Decision<T>(string key, T value)
    {
        if (Due(key, StatusSeconds))
        {
            Every(key, StatusSeconds, $"{key}: returns {value}");
        }

        return value;
    }

    /// <summary>Every key is due again (tests). Expected outcome: true.</summary>
    internal static bool ForgetPacing()
    {
        lock (LastWritten)
        {
            LastWritten.Clear();
        }

        lock (LastTaken)
        {
            LastTaken.Clear();
        }

        return LastWritten.Count + LastTaken.Count == 0;
    }

    /// <summary>
    ///     A value as one short log text: line breaks become " | ", at most 160 characters (then "... (N chars)"), and
    ///     "CHECK OFF" is written "CHECK_OFF" - a logged value must not count as a real failed check.
    /// </summary>
    internal static string Shown(object value)
    {
        return ShownText.Of(value);
    }

    private static bool IsOpen(Dictionary<string, long> table, string key, double seconds)
    {
        lock (table)
        {
            return !table.TryGetValue(key, out long last) ||
                   Clock.ElapsedMilliseconds - last >= seconds * MillisecondsPerSecond;
        }
    }

    private static bool TakeSlot(Dictionary<string, long> table, string key, double seconds)
    {
        lock (table)
        {
            bool open = IsOpen(table, key, seconds);
            if (open)
            {
                if (table.Count >= MostKeys)
                {
                    table.Clear();
                }

                table[key] = Clock.ElapsedMilliseconds;
            }

            return open;
        }
    }
}
