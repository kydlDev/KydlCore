// FlightHost.Triggers.cs - The flight recorder's triggers (any thread: they only queue) and its dumps (main thread)

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Domain;

namespace KydlCore.Features.Diagnostics.Infrastructure;

/// <summary>
///     The flight recorder's triggers (any thread: they only queue) and its dumps (main thread). See FlightHost.cs.
/// </summary>
internal static partial class FlightHost
{
    private const string LogFlightHostLabResultReturnsLine22 = "FlightHost.LabResult: returns (line 22)";
    private const string LogFlightHostLabReset = "FlightHost.LabReset()";
    private const string LogFlightHostLabResetReturnsLine36 = "FlightHost.LabReset: returns (line 36)";
    private const string LogFlightHostModErrorReturnsLine51 = "FlightHost.ModError: returns (line 51)";
    private const string LogFlightHostOnCheckOffReturnsLine62 = "FlightHost.OnCheckOff: returns (line 62)";
    private const string LogFlightHostDumpNowReturnsNullLine = "FlightHost.DumpNow: returns null (line 86)";
    private const string LogFlightHostDumpNowReturnsNullLine2 = "FlightHost.DumpNow: returns null (line 93)";
    private const string LogFlightHostDrainDumps111 = "FlightHost.DrainDumps:111";
    private const string LogFlightHostDrainDumpsReturnsLine111 = "FlightHost.DrainDumps: returns (line 111)";
    private const string LogFlightHostWriteDump128 = "FlightHost.WriteDump:128";
    private const string LogFlightHostWriteDumpReturnsNullLine = "FlightHost.WriteDump: returns null (line 128)";
    private const string LogFlightHostWarnSoon150 = "FlightHost.WarnSoon:150";
    private const string LogFlightHostWarnSoonReturnsLine150 = "FlightHost.WarnSoon: returns (line 150)";

    // ---- triggers (any thread: queue only)
    // ----------------------------------------------------------------------------------------

    /// <summary>DrakesTestLab finished a test: a note, and a dump when it failed.</summary>
    internal static void LabResult(string test, bool failed, string why)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose(
                $"FlightHost.LabResult(test={CoreLog.Shown(test)}, failed={CoreLog.Shown(failed)}, " +
                $"why={CoreLog.Shown(why)})");
        }

        lock (Gate)
        {
            if (_book == null)
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogFlightHostLabResultReturnsLine22);
                }

                return;
            }

            double now = Now;
            string took = _testStart >= 0
                ? $" after {(now - _testStart).ToString("0", CultureInfo.InvariantCulture)} s"
                : "";
            _book.Note(new FlightNote(now, "TestLab",
                $"test {test}: {(failed ? $"FAILED{took} - {TriggerRules.Short(why, 400)}" : $"passed{took}")}"));
            if (failed)
            {
                PendingDumps.Enqueue(new KeyValuePair<string, string>("testlab",
                    $"TestLab failed: {test} - {TriggerRules.Short(why, 200)}"));
            }
        }
    }

    /// <summary>DrakesTestLab reset its state after a test: the next test starts now.</summary>
    internal static void LabReset()
    {
        if (CoreLog.On)
        {
            ModLog.Verbose(LogFlightHostLabReset);
        }

        lock (Gate)
        {
            if (_book == null)
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogFlightHostLabResetReturnsLine36);
                }

                return;
            }

            _testStart = Now;
            _book.Note(new FlightNote(_testStart, "TestLab", "state reset - the next test starts"));
        }
    }

    /// <summary>Is this log source one of the KydlDev mods (a mod that uses ModLog)?</summary>
    internal static bool IsKydlMod(string source)
    {
        return source != null && Array.IndexOf(ModContexts.Names(), source) >= 0;
    }

    /// <summary>A KydlDev mod wrote an error: a note and a dump (at most one per mod per minute).</summary>
    internal static void ModError(string source, string text)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"FlightHost.ModError(source={CoreLog.Shown(source)}, text={CoreLog.Shown(text)})");
        }

        lock (Gate)
        {
            if (_book == null)
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogFlightHostModErrorReturnsLine51);
                }

                return;
            }

            _book.Note(new FlightNote(Now, source, $"ERROR {TriggerRules.Short(text, 400)}"));
            PendingDumps.Enqueue(new KeyValuePair<string, string>($"error:{source}",
                $"error in {source}: {TriggerRules.Short(text, 200)}"));
        }
    }

    private static void OnCheckOff(ModContext c, string text)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"FlightHost.OnCheckOff(c={CoreLog.Shown(c)}, text={CoreLog.Shown(text)})");
        }

        lock (Gate)
        {
            if (_book == null)
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogFlightHostOnCheckOffReturnsLine62);
                }

                return;
            }

            _book.Note(new FlightNote(Now, c.Name, $"CHECK OFF: {text}"));
            PendingDumps.Enqueue(new KeyValuePair<string, string>($"check-off:{c.Name}",
                $"CHECK OFF in {c.Name}: {TriggerRules.Short(text, 200)}"));
        }
    }

    private static void OnNote(ModContext c, string text)
    {
        if (CoreLog.Due("FlightHost.OnNote", CoreLog.Slow))
        {
            ModLog.Verbose(
                $"FlightHost.OnNote (one in 10 s; every STATUS line of every mod comes here, " +
                $"D-147)(c={CoreLog.Shown(c)}, text={CoreLog.Shown(text)})");
        }

        lock (Gate)
        {
            if (_book != null)
            {
                _book.Note(new FlightNote(Now, c.Name, text));
            }
        }
    }

    // ---- dumps (main thread)
    // ------------------------------------------------------------------------------------------------------

    /// <summary>
    ///     A mod asked for a dump (FlightRecorder.Dump, e.g. its watchdog fired). Off the main thread it is queued for
    ///     the next frame.
    /// </summary>
    /// <returns>The file's path, or null (queued, refused by the gate, or the recorder is off).</returns>
    internal static string DumpNow(string mod, string reason)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"FlightHost.DumpNow(mod={CoreLog.Shown(mod)}, reason={CoreLog.Shown(reason)})");
        }

        if (!_started)
        {
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogFlightHostDumpNowReturnsNullLine);
                }

                return null;
            }
        }

        string full = $"{mod}: {reason ?? "(no reason given)"}";
        if (Thread.CurrentThread.ManagedThreadId != _mainThread)
        {
            lock (Gate)
            {
                PendingDumps.Enqueue(new KeyValuePair<string, string>($"manual:{mod}", full));
            }

            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogFlightHostDumpNowReturnsNullLine2);
                }

                return null;
            }
        }

        double now = Now;
        Sample(now); // the newest moment is in the dump
        _next = now + Interval();
        Note(mod, $"dump asked: {reason}");
        {
            string writeDump = WriteDump($"manual:{mod}", full, now);
            if (CoreLog.On)
            {
                ModLog.Verbose($"FlightHost.DumpNow: returns {CoreLog.Shown(writeDump)} (line 100)");
            }

            return writeDump;
        }
    }

    private static void DrainDumps(double now)
    {
        if (CoreLog.Due("FlightHost.DrainDumps", CoreLog.Brief))
        {
            ModLog.Every("FlightHost.DrainDumps", CoreLog.Brief, $"FlightHost.DrainDumps(now={CoreLog.Shown(now)})");
        }

        while (true)
        {
            KeyValuePair<string, string> d;
            lock (Gate)
            {
                if (PendingDumps.Count == 0)
                {
                    if (CoreLog.Due("FlightHost.DrainDumps:111", CoreLog.Brief))
                    {
                        ModLog.Every(LogFlightHostDrainDumps111, CoreLog.Brief, LogFlightHostDrainDumpsReturnsLine111);
                    }

                    return;
                }

                d = PendingDumps.Dequeue();
            }

            WriteDump(d.Key, d.Value, now);
        }
    }

    private static string WriteDump(string kind, string reason, double now)
    {
        string text;
        lock (Gate)
        {
            if (!_gate.Allow(kind, now, Gap(kind), ModSettings.FlightMaxDumps.Value))
            {
                ModLog.Verbose("FlightRecorder: no dump for '" + reason + "' (" + kind + " had one less than " +
                               Gap(kind) + " s ago, or the limit of "
                               + ModSettings.FlightMaxDumps.Value + " per game start is reached; " + _gate.Refused +
                               " refused so far)");
                {
                    if (CoreLog.Due("FlightHost.WriteDump:128", CoreLog.Brief))
                    {
                        ModLog.Every(LogFlightHostWriteDump128, CoreLog.Brief, LogFlightHostWriteDumpReturnsNullLine);
                    }

                    return null;
                }
            }

            text = _book.Format(reason, now, Window(), DateTime.Now, MaxTracksInDump);
        }

        string path = FlightFiles.Write(reason, text);
        if (path != null)
        {
            LastDumpPath = path;
            ModLog.Info($"FlightRecorder: dump written {path} ({reason})");
        }

        {
            string writeDump = path;
            if (CoreLog.Due("FlightHost.WriteDump:141", CoreLog.Brief))
            {
                ModLog.Every("FlightHost.WriteDump:141", CoreLog.Brief,
                    $"FlightHost.WriteDump: returns {CoreLog.Shown(writeDump)} (line 141)");
            }

            return writeDump;
        }
    }

    // a failed test always gets its dump; repeated CHECK OFF / errors of one mod at most one per minute
    private static double Gap(string kind)
    {
        return kind.StartsWith("testlab", StringComparison.Ordinal) ? 0 : ManualGap(kind);
    }

    private static double ManualGap(string kind)
    {
        return kind.StartsWith("manual", StringComparison.Ordinal) ? 5 : 60;
    }

    private static void WarnSoon(string text)
    {
        if (Now < _nextWarn)
        {
            if (CoreLog.Due("FlightHost.WarnSoon:150", CoreLog.Brief))
            {
                ModLog.Every(LogFlightHostWarnSoon150, CoreLog.Brief, LogFlightHostWarnSoonReturnsLine150);
            }

            return;
        }

        _nextWarn = Now + 10;
        ModLog.Warn(text);
    }
}
