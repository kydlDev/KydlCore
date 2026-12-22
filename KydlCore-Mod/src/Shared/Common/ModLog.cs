// ModLog.cs - SHARED, lives in KydlCore.dll (KydlCore-Mod\src\Shared\Common)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Logging;

namespace KydlCore.Common;

/// <summary>
///     SHARED, lives in KydlCore.dll (KydlCore-Mod\src\Shared\Common). The ONLY place a mod writes log output: every
///     other file calls ModLog.Info / Warn / Error / Verbose / VerboseWarn and never touches a BepInEx logger directly.
///     User standards (every mod, from the start):
///     * Debug messages everywhere, written only while the mod's "Debug logging" switch is on (Verbose / VerboseWarn).
///     With it on, everything is tracked.
///     * Sanitized log: a line identical to one written less than 2.5 s ago (same level + text) is not written again.
///     Errors are always written. One class for all mods: the state (log source, debug switch, repeat filter) is kept
///     per CALLING mod in a <see cref="ModContext" />, so a line always carries the name of the mod that wrote it.
///     Every line carries the date and time; the first line of a game launch is "{date&amp;time} - NEW LOG SESSION
///     STARTS HERE".
/// </summary>
public static partial class ModLog
{
    // ---- look of a log line: edit here and nowhere else ------------------------------------------------------------
    private const int MaxOkSeen = 500;
    private const string TimeFormat = "yyyy-MM-dd HH:mm:ss.fff";
    private const string LineFormat = "{0} - {1}"; // {0} = date & time, {1} = the message

    private const string SessionText = "NEW LOG SESSION STARTS HERE";

    private const string ExpectedPrefix = "expected warning (test): ";

    // A passing check that repeats (once per tick, once per zone ...) would fill the log: per check name one "ok" line
    // every CheckOkSeconds, with how many were left out. A check that is OFF is always written (Warn above).
    private const double CheckOkSeconds = 30.0;

    // ---- repeat filter (user standard, 2026-10-20)
    // -------------------------------------------------------------------- Measured with a Stopwatch (no Unity time),
    // so it works before the game runs and in the unit tests.
    private const double RepeatWindowSeconds = 2.5;
    private const int MaxRemembered = 4000;

    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    // The embedded TimeProvider library must be known to the runtime before the first line is written (Line).
    static ModLog()
    {
        EmbeddedAssemblies.Register();
    }

    /// Is the calling mod's debug switch on? A failing reader counts as off (logging must never take the game down).
    public static bool DebugOn
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        get => ModContexts.AnyDebugOn() && IsDebugOn(ModContexts.For(Assembly.GetCallingAssembly()));
    }
    // ----------------------------------------------------------------------------------------------------------------

    /// Call once, first thing in Plugin.Awake. `debugOn` reads the mod's "Debug logging" config entry (it is bound
    /// later, so it is a function). Expected outcome: the session line is written once; returns whether the source is
    /// set.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Init(ManualLogSource source, string modName, Func<bool> debugOn)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        ctx.Source = source;
        if (!string.IsNullOrEmpty(modName))
        {
            ctx.Name = modName;
        }

        ctx.DebugOn = debugOn;
        StartSession(ctx);
        return ctx.Source == source;
    }

    private static void StartSession(ModContext ctx)
    {
        if (ctx.SessionStarted)
        {
            return;
        }

        ctx.SessionStarted = true;
        Info(ctx, SessionText);
    }

    // Falls back to a source named after the mod when something logs before Init (so no line is ever lost or throws).
    private static ManualLogSource Source(ModContext ctx)
    {
        if (ctx.Source == null)
        {
            ctx.Source = Logger.CreateLogSource(ctx.Name);
        }

        return ctx.Source;
    }

    private static string Line(string entry)
    {
        return string.Format(CultureInfo.InvariantCulture, LineFormat,
            TimeProvider.System.GetLocalNow().ToString(TimeFormat, CultureInfo.InvariantCulture),
            HideSecrets(entry ?? "(null)"));
    }

    // The public entry points resolve the calling mod with Assembly.GetCallingAssembly() (NoInlining keeps that the
    // mod, not KydlCore). Code inside KydlCore that works on behalf of a mod passes the mod's context to the overloads
    // below instead.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Info(string entry)
    {
        Write(ModContexts.For(Assembly.GetCallingAssembly()), LogLevel.Info, entry);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Warn(string entry)
    {
        Write(ModContexts.For(Assembly.GetCallingAssembly()), LogLevel.Warning, entry);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Error(string entry)
    {
        Write(ModContexts.For(Assembly.GetCallingAssembly()), LogLevel.Error, entry);
    }

    /// Info that is only written while the mod's debug switch is on.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Verbose(string entry)
    {
        if (!ModContexts.AnyDebugOn())
        {
            return; // finding the calling mod walks the stack (4-8 us): not for a line nobody writes
        }

        ModContext c = ModContexts.For(Assembly.GetCallingAssembly());
        if (IsDebugOn(c))
        {
            Info(c, entry);
        }
    }

    /// Warning that is only written while the mod's debug switch is on.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void VerboseWarn(string entry)
    {
        if (!ModContexts.AnyDebugOn())
        {
            return;
        }

        ModContext c = ModContexts.For(Assembly.GetCallingAssembly());
        if (IsDebugOn(c))
        {
            Warn(c, entry);
        }
    }

    // On behalf of a mod (its context is known).
    internal static void Info(ModContext c, string entry)
    {
        Write(c, LogLevel.Info, entry);
    }

    internal static void Warn(ModContext c, string entry)
    {
        Write(c, LogLevel.Warning, entry);
    }

    internal static void Error(ModContext c, string entry)
    {
        Write(c, LogLevel.Error, entry);
    }

    internal static void Verbose(ModContext c, string entry)
    {
        if (IsDebugOn(c))
        {
            Info(c, entry);
        }
    }

    internal static void VerboseWarn(ModContext c, string entry)
    {
        if (IsDebugOn(c))
        {
            Warn(c, entry);
        }
    }

    /// Test support: while the returned scope is open, a warning whose text contains `fragment` is written as Info
    /// "expected warning (test): ..." and counted (ExpectedWarning.Count), so a test that provokes a warning on purpose
    /// leaves the console clean and can still assert it happened. Expected outcome: the scope is active; dispose it
    /// (using) at the end of the test.
    public static ExpectedWarning ExpectWarning(string fragment)
    {
        return ExpectedWarning.Open(fragment);
    }

    // ---- expected-value checks (user, 2026-10-24: "something not aligned with the expected result should be a warning
    // at the very least") A diagnostic number that the code can predict is logged WITH its prediction. Inside the
    // tolerance it is a debug line (only with the debug switch on); outside it is a WARNING that is always written, so
    // it is seen without searching. Prefix "CHECK" lets GameProbe count them.

    /// actual should equal expected within +- tolerance. Expected outcome: returns whether it was inside (a warning was
    /// written when not).
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Check(string what, double actual, double expected, double tolerance, string unit)
    {
        return Check(ModContexts.For(Assembly.GetCallingAssembly()), what, actual, expected, tolerance, unit);
    }

    internal static bool Check(ModContext c, string what, double actual, double expected, double tolerance, string unit)
    {
        double off = actual - expected;
        bool inside = !double.IsNaN(actual) && Math.Abs(off) <= Math.Abs(tolerance);
        string text =
            $"{what} = {Num(actual)}{Unit(unit)} (expected {Num(expected)} +- {Num(Math.Abs(tolerance))}{Unit(unit)})";
        if (inside)
        {
            CheckOk(c, what, text);
        }
        else
        {
            Warn(c, $"CHECK OFF: {text}, off by {Num(off)}{Unit(unit)}");
            RaiseCheckOff(c, $"{text}, off by {Num(off)}{Unit(unit)}");
        }

        return inside;
    }

    /// actual should lie in [min, max]. Expected outcome: returns whether it was inside (a warning was written when
    /// not).
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool CheckRange(string what, double actual, double min, double max, string unit)
    {
        return CheckRange(ModContexts.For(Assembly.GetCallingAssembly()), what, actual, min, max, unit);
    }

    internal static bool CheckRange(ModContext c, string what, double actual, double min, double max, string unit)
    {
        bool inside = !double.IsNaN(actual) && actual >= min && actual <= max;
        string text = $"{what} = {Num(actual)}{Unit(unit)} (expected {Num(min)} .. {Num(max)}{Unit(unit)})";
        if (inside)
        {
            CheckOk(c, what, text);
        }
        else
        {
            Warn(c, $"CHECK OFF: {text}");
            RaiseCheckOff(c, text);
        }

        return inside;
    }

    private static void CheckOk(ModContext c, string what, string text)
    {
        Dictionary<string, KeyValuePair<long, int>> OkSeen = c.OkSeen;
        if (!IsDebugOn(c))
        {
            return;
        }

        long now = Stopwatch.GetTimestamp();
        KeyValuePair<long, int> e;
        if (OkSeen.TryGetValue(what, out e) && (now - e.Key) / (double)Stopwatch.Frequency < CheckOkSeconds)
        {
            OkSeen[what] = new KeyValuePair<long, int>(e.Key, e.Value + 1);
            return;
        }

        if (OkSeen.Count > MaxOkSeen)
        {
            OkSeen.Clear();
        }

        OkSeen[what] = new KeyValuePair<long, int>(now, 0);
        Info(c,
            $"CHECK " +
            $"ok:" +
            $" {text}{MoreOfThisCheck(e.Value)}");
    }

    /// <summary>Expected outcome: the " [N more ...]" end of a check line, empty when none was left out.</summary>
    private static string MoreOfThisCheck(int left)
    {
        return left > 0
            ? $" [{left} more of this check ok in the last {CheckOkSeconds.ToString("0")} s not written]"
            : "";
    }

    private static string Num(double v)
    {
        return v.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string Unit(string unit)
    {
        return string.IsNullOrEmpty(unit) ? "" : $" {unit}";
    }

    internal static bool IsDebugOn(ModContext c)
    {
        try
        {
            return c.DebugOn != null && c.DebugOn();
        }
        catch (Exception e) // the mod's switch may throw while its config entry is not bound yet: off
        {
            CaughtLog.Report("ModLog.IsDebugOn", e);
            return false;
        }
    }

    /// Test support: forget every line seen so far (a fresh game launch). Expected outcome: the table is empty
    /// afterwards.
    internal static bool ResetRepeats(ModContext c)
    {
        lock (c.RepeatLock)
        {
            c.LastWritten.Clear();
            return c.LastWritten.Count == 0;
        }
    }

    /// Expected outcome: true exactly when the same level + text was written within the window (then it is skipped).
    internal static bool IsRepeat(ModContext c, LogLevel level, string entry)
    {
        Dictionary<string, double> LastWritten = c.LastWritten;
        if (level == LogLevel.Error)
        {
            return false;
        }

        // Stryker disable once String : the separator only matters if a level number could run into the text; the
        // levels used (4, 16) can't
        string key = $"{(int)level}|{entry ?? ""}";
        double now = Clock.Elapsed.TotalSeconds, last;
        lock (c.RepeatLock)
        {
            // Stryker disable once Equality : < vs <= differ only when the Stopwatch gap is exactly 2.5 s
            bool repeat = LastWritten.TryGetValue(key, out last) && now - last < RepeatWindowSeconds;
            if (!repeat)
            {
                LastWritten[key] = now;
            }

            if (LastWritten.Count > MaxRemembered)
            {
                DropOld(LastWritten, now);
            }

            return repeat;
        }
    }

    private static void DropOld(Dictionary<string, double> LastWritten, double now)
    {
        var old = new List<string>();
        // Stryker disable once Equality : >= vs > differ only when a line is exactly 2.5 s old
        foreach (KeyValuePair<string, double> kv in LastWritten)
        {
            if (now - kv.Value >= RepeatWindowSeconds)
            {
                old.Add(kv.Key);
            }
        }

        foreach (string k in old)
        {
            LastWritten.Remove(k);
        }
    }

    // The single line that actually writes. A failure while logging is swallowed: logging must never take the game
    // down.
    private static void Write(ModContext c, LogLevel level, string entry)
    {
        try
        {
            if (level == LogLevel.Warning && ExpectedWarning.Absorb(entry))
            {
                level = LogLevel.Info;
                entry = ExpectedPrefix + entry;
            }

            if (IsRepeat(c, level, entry))
            {
                return;
            }

            // synchronous on purpose: BepInEx's UnityLogListener calls Unity's native log, which must not run off the
            // game thread (a background writer froze a relog, GunPowdered a16full2, 2026-11-21)
            Source(c).Log(level, Line(entry));
        }
        catch (ObjectDisposedException e)
        {
            /* the BepInEx log is closed while the game shuts down */
            CaughtLog.Report("ModLog.Write", e);
        }
        catch (Exception e)
        {
            /* last resort: never throw out of the logger */
            CaughtLog.Report("ModLog.Write", e);
        }
    }
}
