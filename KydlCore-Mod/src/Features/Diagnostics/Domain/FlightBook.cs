// FlightBook.cs - The flight recorder's memory (user, 2026-11-06: "track everything"): the last N samples of every
// tracked objec

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using KydlCore.Core;

namespace KydlCore.Features.Diagnostics.Domain;

/// <summary>
///     The flight recorder's memory (user, 2026-11-06: "track everything"): the last N samples of every tracked object,
///     a timeline of notes (state changes, decisions, test results, CHECK OFF) and of environment samples (frame rate,
///     simulation area), and the text of a dump. Everything stays in memory; nothing is written until something goes
///     wrong (the infrastructure writes <see cref="Format" /> to a file). Pure C#: no Unity, no game types, no logging,
///     so it is unit tested. Not thread-safe: the owner locks.
/// </summary>
internal sealed class FlightBook
{
    private const int PadLeft9 = 9;
    private const int PadLeft7 = 7;

    private readonly FlightRing<FlightNote> _env;
    private readonly FlightRing<FlightNote> _notes;

    private readonly Dictionary<string, Track> _tracks = new(StringComparer.Ordinal);

    /// <summary>Creates an empty book.</summary>
    /// <param name="samplesPerTrack">
    ///     Samples kept per tracked object (the window divided by the sample interval).
    /// </param>
    /// <param name="notes">Timeline notes kept.</param>
    /// <param name="envSamples">Environment samples kept.</param>
    internal FlightBook(int samplesPerTrack, int notes, int envSamples)
    {
        if (CoreLog.Due("Track.FlightBook", CoreLog.Brief))
        {
            CoreLog.Every("Track.FlightBook", CoreLog.Brief,
                $"Track.FlightBook(samplesPerTrack={CoreLog.Shown(samplesPerTrack)}, notes={CoreLog.Shown(notes)}, " +
                $"envSamples={CoreLog.Shown(envSamples)})");
        }

        SamplesPerTrack = Math.Max(1, samplesPerTrack);
        _notes = new FlightRing<FlightNote>(Math.Max(1, notes));
        _env = new FlightRing<FlightNote>(Math.Max(1, envSamples));
    }

    /// <summary>Samples kept per tracked object.</summary>
    internal int SamplesPerTrack { get; }

    /// <summary>How many objects are tracked (gone ones included until <see cref="Prune" /> drops them).</summary>
    internal int TrackCount => _tracks.Count;

    /// <summary>Is this key tracked?</summary>
    internal bool IsTracked(string key)
    {
        return key != null && _tracks.ContainsKey(key);
    }

    /// <summary>
    ///     Starts tracking a key, or renames it and clears its "gone" mark when it is already tracked (its history is
    ///     kept).
    /// </summary>
    /// <returns>Whether the key is tracked afterwards (false for a null or empty key).</returns>
    internal bool Start(string key, string mod, string label, double now)
    {
        if (CoreLog.Due("Track.Start", CoreLog.Brief))
        {
            CoreLog.Every("Track.Start", CoreLog.Brief,
                $"Track.Start(key={CoreLog.Shown(key)}, mod={CoreLog.Shown(mod)}, label={CoreLog.Shown(label)}, " +
                $"now={CoreLog.Shown(now)})");
        }

        if (string.IsNullOrEmpty(key))
        {
            {
                bool isTracked = IsTracked(key);
                if (CoreLog.Due("Track.Start:59", CoreLog.Brief))
                {
                    CoreLog.Every("Track.Start:59", CoreLog.Brief,
                        $"Track.Start: returns {CoreLog.Shown(isTracked)} (line 59)");
                }

                return isTracked;
            }
        }

        if (!_tracks.TryGetValue(key, out Track t))
        {
            t = new Track { Samples = new FlightRing<FlightSample>(SamplesPerTrack) };
            _tracks[key] = t;
        }

        t.Mod = mod ?? "";
        t.Label = string.IsNullOrEmpty(label) ? key : label;
        t.LastActivity = now;
        t.GoneAt = -1;
        {
            bool start = IsTracked(key);
            if (CoreLog.Due("Track.Start:72", CoreLog.Brief))
            {
                CoreLog.Every("Track.Start:72", CoreLog.Brief,
                    $"Track.Start: returns {CoreLog.Shown(start)} (line 72)");
            }

            return start;
        }
    }

    /// <summary>Stops tracking a key and forgets its samples.</summary>
    /// <returns>Whether the key was tracked before.</returns>
    internal bool Stop(string key)
    {
        return key != null && _tracks.Remove(key);
    }

    /// <summary>
    ///     Adds a sample to a tracked key (a sample also clears the key's "gone" mark: the object came back).
    /// </summary>
    /// <returns>Whether the sample was stored (false for a key that is not tracked).</returns>
    internal bool Add(string key, FlightSample sample)
    {
        if (CoreLog.Due("Track.Add", CoreLog.Brief))
        {
            CoreLog.Every("Track.Add", CoreLog.Brief,
                $"Track.Add(key={CoreLog.Shown(key)}, sample={CoreLog.Shown(sample)})");
        }

        if (key == null || !_tracks.TryGetValue(key, out Track t))
        {
            {
                bool isTracked = IsTracked(key);
                if (CoreLog.Due("Track.Add:86", CoreLog.Brief))
                {
                    CoreLog.Every("Track.Add:86", CoreLog.Brief,
                        $"Track.Add: returns {CoreLog.Shown(isTracked)} (line 86)");
                }

                return isTracked;
            }
        }

        t.Samples.Add(sample);
        t.LastActivity = sample.Time;
        t.GoneAt = -1;
        {
            bool add = t.Samples.Count > 0;
            if (CoreLog.Due("Track.Add:92", CoreLog.Brief))
            {
                CoreLog.Every("Track.Add:92", CoreLog.Brief, $"Track.Add: returns {CoreLog.Shown(add)} (line 92)");
            }

            return add;
        }
    }

    /// <summary>
    ///     Marks a tracked key as gone (its object and its saved data no longer exist); the history stays until
    ///     <see cref="Prune" />.
    /// </summary>
    /// <returns>Whether the key is marked gone afterwards.</returns>
    internal bool MarkGone(string key, double now)
    {
        if (CoreLog.Due("Track.MarkGone", CoreLog.Brief))
        {
            CoreLog.Every("Track.MarkGone", CoreLog.Brief,
                $"Track.MarkGone(key={CoreLog.Shown(key)}, now={CoreLog.Shown(now)})");
        }

        if (key == null || !_tracks.TryGetValue(key, out Track t))
        {
            {
                bool isTracked = IsTracked(key);
                if (CoreLog.Due("Track.MarkGone:102", CoreLog.Brief))
                {
                    CoreLog.Every("Track.MarkGone:102", CoreLog.Brief,
                        $"Track.MarkGone: returns {CoreLog.Shown(isTracked)} (line 102)");
                }

                return isTracked;
            }
        }

        if (t.GoneAt < 0)
        {
            t.GoneAt = now;
        }

        {
            bool markGone = t.GoneAt >= 0;
            if (CoreLog.Due("Track.MarkGone:110", CoreLog.Brief))
            {
                CoreLog.Every("Track.MarkGone:110", CoreLog.Brief,
                    $"Track.MarkGone: returns {CoreLog.Shown(markGone)} (line 110)");
            }

            return markGone;
        }
    }

    /// <summary>Drops the keys that have been gone for longer than <paramref name="goneSeconds" />.</summary>
    /// <returns>How many were dropped.</returns>
    internal int Prune(double now, double goneSeconds)
    {
        if (CoreLog.Due("Track.Prune", CoreLog.Brief))
        {
            CoreLog.Every("Track.Prune", CoreLog.Brief,
                $"Track.Prune(now={CoreLog.Shown(now)}, goneSeconds={CoreLog.Shown(goneSeconds)})");
        }

        var old = _tracks.Where(kv => kv.Value.GoneAt >= 0 && now - kv.Value.GoneAt > goneSeconds).Select(kv => kv.Key)
            .ToList();
        foreach (string key in old)
        {
            _tracks.Remove(key);
        }

        {
            int count = old.Count;
            if (CoreLog.Due("Track.Prune:124", CoreLog.Brief))
            {
                CoreLog.Every("Track.Prune:124", CoreLog.Brief,
                    $"Track.Prune: returns {CoreLog.Shown(count)} (line 124)");
            }

            return count;
        }
    }

    /// <summary>Adds a timeline note. Returns how many notes are kept now.</summary>
    internal int Note(FlightNote note)
    {
        return _notes.Add(note);
    }

    /// <summary>Adds an environment sample. Returns how many are kept now.</summary>
    internal int Env(FlightNote sample)
    {
        return _env.Add(sample);
    }

    /// <summary>
    ///     The text of a dump: the reason, the environment, the notes and every tracked object's samples of the last
    ///     <paramref name="windowSeconds" />, newest activity first, at most <paramref name="maxTracks" /> objects.
    ///     Times are wall-clock times (a sample's time is placed relative to <paramref name="wallNow" />), so they line
    ///     up with the BepInEx log.
    /// </summary>
    internal string Format(string reason, double now, double windowSeconds, DateTime wallNow, int maxTracks)
    {
        if (CoreLog.Due("Track.Format", CoreLog.Brief))
        {
            CoreLog.Every("Track.Format", CoreLog.Brief,
                $"Track.Format(reason={CoreLog.Shown(reason)}, now={CoreLog.Shown(now)}, " +
                $"windowSeconds={CoreLog.Shown(windowSeconds)}, wallNow={CoreLog.Shown(wallNow)}, " +
                $"maxTracks={CoreLog.Shown(maxTracks)})");
        }

        double from = now - Math.Max(1, windowSeconds);
        var sb = new StringBuilder();
        sb.Append("FLIGHT RECORDER DUMP - ").AppendLine(reason ?? "(no reason)");
        sb.Append("written ").Append(wallNow.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
            .Append(", window ").Append(Num(windowSeconds, "0")).Append(" s (from ").Append(Clock(from, now, wallNow))
            .Append("), ")
            .Append(_tracks.Count).AppendLine(" tracked object(s)");
        sb.AppendLine();

        sb.AppendLine("== environment");
        foreach (FlightNote e in _env.Items(x => x.Time >= from))
        {
            sb.Append(Clock(e.Time, now, wallNow)).Append("  ").AppendLine(e.Text);
        }

        sb.AppendLine();
        sb.AppendLine("== timeline (state changes, decisions, test results, CHECK OFF, errors)");
        foreach (FlightNote n in _notes.Items(x => x.Time >= from))
        {
            sb.Append(Clock(n.Time, now, wallNow)).Append("  [").Append(n.Source).Append("] ").AppendLine(n.Text);
        }

        foreach (KeyValuePair<string, Track> kv in _tracks.OrderByDescending(kv => kv.Value.LastActivity)
                     .ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(Math.Max(1, maxTracks)))
        {
            AppendTrack(sb, kv.Key, kv.Value, from, now, wallNow);
        }

        if (_tracks.Count > maxTracks)
        {
            sb.AppendLine().Append("(").Append(_tracks.Count - maxTracks)
                .AppendLine(" more tracked object(s) not written)");
        }

        {
            string toString = sb.ToString();
            if (CoreLog.Due("Track.Format:172", CoreLog.Brief))
            {
                CoreLog.Every("Track.Format:172", CoreLog.Brief,
                    $"Track.Format: returns {CoreLog.Shown(toString)} (line 172)");
            }

            return toString;
        }
    }

    private static void AppendTrack(StringBuilder sb, string key, Track t, double from, double now, DateTime wallNow)
    {
        if (CoreLog.Due("Track.AppendTrack", CoreLog.Brief))
        {
            CoreLog.Every("Track.AppendTrack", CoreLog.Brief,
                $"Track.AppendTrack(sb={CoreLog.Shown(sb)}, key={CoreLog.Shown(key)}, t={CoreLog.Shown(t)}, " +
                $"from={CoreLog.Shown(from)}, now={CoreLog.Shown(now)}, wallNow={CoreLog.Shown(wallNow)})");
        }

        sb.AppendLine();
        sb.Append("== ").Append(t.Mod).Append(" / ").Append(t.Label).Append(" (").Append(key).Append(')');
        if (t.GoneAt >= 0)
        {
            sb.Append("  GONE since ").Append(Clock(t.GoneAt, now, wallNow));
        }

        sb.AppendLine();
        sb.AppendLine("time              x         y         z     m/s  facts (\"same\" = unchanged)");
        string previous = null;
        foreach (FlightSample s in t.Samples.Items(x => x.Time >= from))
        {
            sb.Append(Clock(s.Time, now, wallNow)).Append(' ')
                .Append(Num(s.X, "0.0").PadLeft(PadLeft9)).Append(' ').Append(Num(s.Y, "0.0").PadLeft(PadLeft9))
                .Append(' ')
                .Append(Num(s.Z, "0.0").PadLeft(PadLeft9)).Append(' ')
                .Append(Num(s.Speed, "0.00").PadLeft(PadLeft7)).Append("  ")
                .AppendLine(s.Facts == previous ? "same" : s.Facts);
            previous = s.Facts;
        }
    }

    private static string Clock(double t, double now, DateTime wallNow)
    {
        return wallNow.AddSeconds(t - now).ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
    }

    private static string Num(double v, string format)
    {
        return v.ToString(format, CultureInfo.InvariantCulture);
    }

    private sealed class Track
    {
        internal double GoneAt = -1;
        internal string Label;
        internal double LastActivity;
        internal string Mod;
        internal FlightRing<FlightSample> Samples;
    }
}
