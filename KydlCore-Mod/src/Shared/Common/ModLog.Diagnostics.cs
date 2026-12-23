// ModLog.Diagnostics.cs - Diagnostics from the start (user, 2026-11-06, after a night of runs where the cause only
// showed in lines added

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace KydlCore.Common;

/// <summary>
///     Diagnostics from the start (user, 2026-11-06, after a night of runs where the cause only showed in lines added
///     afterwards): three helpers that make the right log line the easy one, and the hooks KydlCore's flight recorder
///     listens to.
///     * <see cref="State" />: a state change with its reason ("STATE guard: idle -> fighting (Greyling attacks the
///     owner)").
///     * <see cref="Decision" />: a choice with its inputs and its outcome ("DECISION next target -> Beech1 (ordered
///     source, 12 m)").
///     * <see cref="Every" />: a status line for code that runs every frame, written at most once per key and interval.
///     All three are debug lines in the log (written only while the mod's debug switch is on) AND always go to the
///     flight recorder's in-memory timeline, so a dump after a failure shows them even when the debug log was off.
/// </summary>
public static partial class ModLog
{
    /// <summary>What every Discord webhook address holds.</summary>
    internal const string WebhookPath = "/api/webhooks/";

    // When a status key was last taken by any mod: the quick answer while no mod writes debug lines (JustTaken).
    private static readonly Dictionary<string, double> TakenLast = new();

    private static readonly Regex WebhookAddress = new(WebhookPath + @"[^\s""',)\]]+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1d));

    /// <summary>
    ///     Raised for every CHECK OFF warning (mod context, the check's text). The flight recorder writes a dump.
    /// </summary>
    internal static event EventHandler<ModLogEventArgs> CheckOffWritten;

    /// <summary>
    ///     Raised for every <see cref="State" />, <see cref="Decision" /> and written <see cref="Every" /> line (mod
    ///     context, text).
    /// </summary>
    internal static event EventHandler<ModLogEventArgs> NoteWritten;

    /// <summary>
    ///     A state change: what changed, from which state to which, and why. Written as "STATE what: from -> to
    ///     (reason)".
    /// </summary>
    /// <returns>Whether the state really changed (from and to differ).</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool State(string what, string from, string to, string reason)
    {
        ModContext c = ModContexts.For(Assembly.GetCallingAssembly());
        string text =
            $"STATE {what ?? "?"}: {from ?? "-"} -> {to ?? "-"}{(string.IsNullOrEmpty(reason) ? "" : $" ({reason})")}";
        Verbose(c, text);
        RaiseNote(c, text);
        return !string.Equals(from, to, StringComparison.Ordinal);
    }

    /// <summary>
    ///     A decision: what was decided, the outcome, and the inputs that decided it (with units). Written as "DECISION
    ///     what -> outcome (inputs)".
    /// </summary>
    /// <returns>
    ///     The outcome, so a method can end with <c>return ModLog.Decision("next target", picked, "...")</c>.
    /// </returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string Decision(string what, string outcome, string inputs)
    {
        ModContext c = ModContexts.For(Assembly.GetCallingAssembly());
        string text =
            $"DECISION {what ?? "?"} -> {outcome ?? "(none)"}{(string.IsNullOrEmpty(inputs) ? "" : $" ({inputs})")}";
        Verbose(c, text);
        RaiseNote(c, text);
        return outcome;
    }

    /// <summary>
    ///     A status line for per-frame code: written at most once every <paramref name="seconds" /> per
    ///     <paramref name="key" /> (the first call always). When the entry is expensive to build, check
    ///     <see cref="IsDue" /> first: <c>if (ModLog.IsDue("chase", 5)) ModLog.Every("chase", 5, Describe());</c>.
    /// </summary>
    /// <returns>Whether the line was due (and was handed to the log and the flight recorder).</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Every(string key, double seconds, string entry)
    {
        if (JustTaken(key, seconds))
        {
            return false;
        }

        ModContext c = ModContexts.For(Assembly.GetCallingAssembly());
        bool due = TakeDue(c, key, seconds);
        if (due)
        {
            string text = $"STATUS {key ?? "?"}: {entry ?? ""}";
            Verbose(c, text);
            RaiseNote(c, text);
        }

        return due;
    }

    /// <summary>
    ///     Would <see cref="Every" /> write this key now? (Does not use up the slot: call it to skip building an
    ///     expensive entry.)
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool IsDue(string key, double seconds)
    {
        if (JustTaken(key, seconds))
        {
            return false;
        }

        ModContext c = ModContexts.For(Assembly.GetCallingAssembly());
        lock (c.RepeatLock)
        {
            return !c.EveryLast.TryGetValue(key ?? "", out double last) ||
                   Clock.Elapsed.TotalSeconds - last >= Math.Max(0, seconds);
        }
    }

    /// <summary>
    ///     The answer for code that runs every frame while no mod writes debug lines: finding the calling mod walks the
    ///     stack (4-8 us per call, WSADMounts 2026-12-22), so a key that was taken inside its interval is refused
    ///     before that. Two mods with the same key then share one slot; that only thins out the flight recorder.
    /// </summary>
    private static bool JustTaken(string key, double seconds)
    {
        if (ModContexts.AnyDebugOn())
        {
            return false;
        }

        lock (TakenLast)
        {
            return TakenLast.TryGetValue(key ?? "", out double last) && Clock.Elapsed.TotalSeconds - last < seconds;
        }
    }

    /// Test support: every status key is due again. Expected outcome: true.
    internal static bool ForgetTaken()
    {
        lock (TakenLast)
        {
            TakenLast.Clear();
            return TakenLast.Count == 0;
        }
    }

    private static void NoteTaken(string key, double now)
    {
        lock (TakenLast)
        {
            if (TakenLast.Count > MaxRemembered)
            {
                TakenLast.Clear();
            }

            TakenLast[key] = now;
        }
    }

    private static bool TakeDue(ModContext c, string key, double seconds)
    {
        string k = key ?? "";
        double now = Clock.Elapsed.TotalSeconds;
        lock (c.RepeatLock)
        {
            bool due = !c.EveryLast.TryGetValue(k, out double last) || now - last >= Math.Max(0, seconds);
            if (due)
            {
                if (c.EveryLast.Count > MaxRemembered)
                {
                    c.EveryLast.Clear();
                }

                c.EveryLast[k] = now;
                NoteTaken(k, now);
            }

            return due;
        }
    }

    // A listener that throws must never break the logger (logging must never take the game down).
    private static void RaiseNote(ModContext c, string text)
    {
        EventHandler<ModLogEventArgs> handler = NoteWritten;
        if (handler == null)
        {
            return;
        }

        try
        {
            handler(null, new ModLogEventArgs(c, text));
        }
        catch (InvalidOperationException e)
        {
            /* the recorder is stopping (plugin unload) */
            CaughtLog.Report("ModLog.RaiseNote", e);
        }
        catch (Exception e)
        {
            /* last resort */
            CaughtLog.Report("ModLog.RaiseNote", e);
        }
    }

    private static void RaiseCheckOff(ModContext c, string text)
    {
        EventHandler<ModLogEventArgs> handler = CheckOffWritten;
        if (handler == null)
        {
            return;
        }

        try
        {
            handler(null, new ModLogEventArgs(c, text));
        }
        catch (InvalidOperationException e)
        {
            /* the recorder is stopping (plugin unload) */
            CaughtLog.Report("ModLog.RaiseCheckOff", e);
        }
        catch (Exception e)
        {
            /* last resort */
            CaughtLog.Report("ModLog.RaiseCheckOff", e);
        }
    }

    /// <summary>
    ///     Players share their logs, and whoever has the address of a Discord webhook can post in that channel.
    ///     Expected outcome: the line without the part of the address that gives access.
    /// </summary>
    internal static string HideSecrets(string entry)
    {
        return entry.IndexOf(WebhookPath, StringComparison.OrdinalIgnoreCase) < 0
            ? entry
            : WebhookAddress.Replace(entry, WebhookPath + "(hidden)");
    }
}
