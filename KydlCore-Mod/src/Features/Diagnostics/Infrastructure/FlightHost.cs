// FlightHost.cs - KydlCore's flight recorder (user, 2026-11-06): always on, in memory, near-zero cost

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Domain;
using UnityEngine;
using Logger = BepInEx.Logging.Logger;

namespace KydlCore.Features.Diagnostics.Infrastructure;

/// <summary>
///     KydlCore's flight recorder (user, 2026-11-06): always on, in memory, near-zero cost. Every sample interval it
///     records the environment (frame rate, the game's simulation area, quality, the player) and every object a mod
///     tracks (position, speed, health, AI target, network owner, zone loaded, the mod's own facts - and for an object
///     that is not loaded any more, where its saved data says it is). The timeline also gets every ModLog.State /
///     Decision / Every line, every CHECK OFF, DrakesTestLab's test results and errors of KydlDev mods. Nothing is
///     written until something goes wrong: a failed TestLab test, a CHECK OFF, an error of a KydlDev mod, or a mod's
///     own FlightRecorder.Dump (a watchdog). Then the last window is written to BepInEx\cache\KydlCore\flight\
///     (FlightFiles). Threads: log lines and ModLog events arrive on any thread and only queue under
///     <see cref="Gate" />; sampling and writing run on the main thread (Plugin.Update -> <see cref="Tick" />).
/// </summary>
internal static partial class FlightHost
{
    private const double MaxSampleSeconds = 10.0;
    private const int MaxWindowSeconds = 600;
    private const int MinSamples = 2;
    private const double Max0_25 = 0.25;
    private const int Max30 = 30;
    private const int Min2400 = 2400;

    private const int MaxTracked = 200;
    private const int NotesKept = 800;
    private const int MaxTracksInDump = 40;
    private const double GoneKeepSeconds = 600;

    private static readonly object Gate = new();
    private static readonly Stopwatch Clock = new();
    private static readonly Dictionary<string, Entry> Entries = new(StringComparer.Ordinal);
    private static readonly Queue<KeyValuePair<string, string>> PendingDumps = new(); // kind, reason
    private static FlightBook _book;
    private static DumpGate _gate;
    private static FlightListener _listener;
    private static int _mainThread;
    private static volatile bool _started;
    private static double _next;
    private static double _lastEnv;
    private static double _testStart = -1;
    private static double _nextWarn;
    private static int _frames;
    private static int _capacity;
    private static bool _fullWarned;

    /// <summary>The newest dump file, or null when none was written in this game start.</summary>
    internal static string LastDumpPath { get; private set; }

    /// <summary>How many objects are tracked now.</summary>
    internal static int TrackedCount
    {
        get
        {
            lock (Gate)
            {
                return Entries.Count;
            }
        }
    }

    private static double Now => Clock.Elapsed.TotalSeconds;

    private static double Interval()
    {
        return Math.Max(Max0_25, Math.Min(MaxSampleSeconds, ModSettings.FlightSampleSeconds.Value));
    }

    private static double Window()
    {
        return Math.Max(Max30, Math.Min(MaxWindowSeconds, ModSettings.FlightWindowSeconds.Value));
    }

    private static int Capacity()
    {
        return Math.Max(MinSamples, Math.Min(Min2400, (int)Math.Ceiling(Window() / Interval()) + 1));
    }

    // ---- start / stop (DiagnosticsFeature)
    // ------------------------------------------------------------------------------------------

    /// <summary>Starts recording. Expected outcome: true when it is recording afterwards.</summary>
    internal static bool Start()
    {
        lock (Gate)
        {
            _mainThread = Thread.CurrentThread.ManagedThreadId;
            Clock.Restart();
            _capacity = Capacity();
            _book = new FlightBook(_capacity, NotesKept, _capacity);
            _gate = new DumpGate();
            Entries.Clear();
            PendingDumps.Clear();
            _next = 0;
            _lastEnv = 0;
            _frames = 0;
        }

        _listener = new FlightListener();
        Logger.Listeners.Add(_listener);
        ModLog.CheckOffWritten += OnCheckOff;
        ModLog.NoteWritten += OnNote;
        int pruned = FlightFiles.Prune(ModSettings.FlightKeepDays.Value, ModSettings.FlightKeepFiles.Value);
        _started = true;
        ModLog.Verbose("FlightRecorder: started - sample every " +
                       Interval().ToString("0.##", CultureInfo.InvariantCulture) + " s, window " + Window() + " s ("
                       + _capacity + " samples per object), at most " + ModSettings.FlightMaxDumps.Value +
                       " dump(s) per game start, " + pruned
                       + " old dump(s) removed, folder " + FlightFiles.Dir());
        {
            bool startResult = _started;
            if (CoreLog.Due("Entry.Start:106", CoreLog.Brief))
            {
                ModLog.Every("Entry.Start:106", CoreLog.Brief,
                    $"Entry.Start: returns {CoreLog.Shown(startResult)} (line 106)");
            }

            return startResult;
        }
    }

    /// <summary>Stops recording (plugin unload). Expected outcome: true when it is stopped afterwards.</summary>
    internal static bool Stop()
    {
        _started = false;
        ModLog.CheckOffWritten -= OnCheckOff;
        ModLog.NoteWritten -= OnNote;
        if (_listener != null)
        {
            Logger.Listeners.Remove(_listener);
            _listener = null;
        }

        ModLog.Verbose(
            $"FlightRecorder: stopped ({(_gate != null ? _gate.Written : 0)} dump(s) written this game start)");
        return !_started;
    }

    // ---- tracking (FlightRecorder, the public API)
    // ---------------------------------------------------------------------------------

    /// <summary>
    ///     Tracks an object for a mod (again: its target, label and facts are replaced, its history is kept).
    /// </summary>
    /// <returns>Whether it is tracked afterwards.</returns>
    internal static bool Track(ModContext mod, Component target, string label, Func<string> facts)
    {
        if (CoreLog.Due("Entry.Track", CoreLog.Brief))
        {
            ModLog.Every("Entry.Track", CoreLog.Brief,
                $"Entry.Track(mod={CoreLog.Shown(mod)}, target={CoreLog.Shown(target)}, " +
                $"label={CoreLog.Shown(label)}, facts={CoreLog.Shown(facts)})");
        }

        if (!_started || target == null)
        {
            {
                bool track = _started && target != null;
                if (CoreLog.Due("Entry.Track:134", CoreLog.Brief))
                {
                    ModLog.Every("Entry.Track:134", CoreLog.Brief,
                        $"Entry.Track: returns {CoreLog.Shown(track)} (line 134)");
                }

                return track;
            }
        }

        ZNetView view = target.GetComponentInParent<ZNetView>();
        bool hasId = view != null && view.IsValid();
        ZDOID id = IdOf(view, hasId);
        bool registered = Register(mod, target, label, facts, (view, hasId, id), Key(target, hasId, id));
        if (CoreLog.Due("Entry.Track:end", CoreLog.Brief))
        {
            ModLog.Every("Entry.Track:end", CoreLog.Brief, $"Entry.Track: returns {CoreLog.Shown(registered)} (end)");
        }

        return registered;
    }

    private static bool Register(ModContext mod, Component target, string label, Func<string> facts,
        (ZNetView View, bool HasId, ZDOID Id) net, string key)
    {
        if (CoreLog.Due("FlightHost.Register", CoreLog.Brief))
        {
            ModLog.Every("FlightHost.Register", CoreLog.Brief,
                $"FlightHost.Register(mod={CoreLog.Shown(mod)}, label={CoreLog.Shown(label)}, " +
                $"key={CoreLog.Shown(key)})");
        }

        lock (Gate)
        {
            if (!Entries.TryGetValue(key, out Entry e))
            {
                if (Entries.Count >= MaxTracked)
                {
                    WarnFullOnce(mod.Name, label);
                    {
                        bool containsKey = Entries.ContainsKey(key);
                        if (CoreLog.Due("Entry.Track:148", CoreLog.Brief))
                        {
                            ModLog.Every("Entry.Track:148", CoreLog.Brief,
                                $"Entry.Track: returns {CoreLog.Shown(containsKey)} (line 148)");
                        }

                        return containsKey;
                    }
                }

                e = new Entry();
                Entries[key] = e;
            }

            e.Target = target;
            e.Character = target.GetComponentInParent<Character>();
            e.Ai = target.GetComponentInParent<MonsterAI>();
            e.View = net.View;
            e.Id = net.Id;
            e.HasId = net.HasId;
            e.Facts = facts;
            e.Mod = mod.Name;
            e.Label = LabelOf(label, target);
            e.Gone = false;
            e.LastTime = -1;
            _book.Start(key, e.Mod, e.Label, Now);
            _book.Note(new FlightNote(Now, e.Mod, $"tracking {e.Label} ({key})"));
            {
                bool isTracked = _book.IsTracked(key);
                if (CoreLog.Due("Entry.Track:168", CoreLog.Brief))
                {
                    ModLog.Every("Entry.Track:168", CoreLog.Brief,
                        $"Entry.Track: returns {CoreLog.Shown(isTracked)} (line 168)");
                }

                return isTracked;
            }
        }
    }

    private static ZDOID IdOf(ZNetView view, bool hasId)
    {
        return hasId ? view.GetZDO().m_uid : default;
    }

    private static string LabelOf(string label, Component target)
    {
        return string.IsNullOrEmpty(label) ? target.name : label;
    }

    /// <summary>Stops tracking an object. Returns whether it was tracked.</summary>
    internal static bool Untrack(Component target)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"Entry.Untrack(target={CoreLog.Shown(target)})");
        }

        if (target == null)
        {
            {
                bool untrackResult = target != null;
                if (CoreLog.IsOn())
                {
                    ModLog.Verbose($"Entry.Untrack: returns {CoreLog.Shown(untrackResult)} (line 178)");
                }

                return untrackResult;
            }
        }

        lock (Gate)
        {
            string key = null;
            foreach (KeyValuePair<string, Entry> kv in Entries)
            {
                if (ReferenceEquals(kv.Value.Target, target))
                {
                    key = kv.Key;
                    break;
                }
            }

            bool removed = key != null && Entries.Remove(key);
            if (removed && _book != null)
            {
                _book.Stop(key);
            }

            {
                bool removedResult = removed;
                if (CoreLog.IsOn())
                {
                    ModLog.Verbose($"Entry.Untrack: returns {CoreLog.Shown(removedResult)} (line 199)");
                }

                return removedResult;
            }
        }
    }

    /// <summary>A line on the timeline (any thread). Returns whether it was stored.</summary>
    internal static bool Note(string source, string text)
    {
        if (CoreLog.Due("Entry.Note", CoreLog.Brief))
        {
            ModLog.Every("Entry.Note", CoreLog.Brief,
                $"Entry.Note(source={CoreLog.Shown(source)}, text={CoreLog.Shown(text)})");
        }

        lock (Gate)
        {
            {
                bool note = _book != null && _book.Note(new FlightNote(Now, source, text)) > 0;
                if (CoreLog.Due("Entry.Note:209", CoreLog.Brief))
                {
                    ModLog.Every("Entry.Note:209", CoreLog.Brief,
                        $"Entry.Note: returns {CoreLog.Shown(note)} (line 209)");
                }

                return note;
            }
        }
    }

    private static string Key(Component target, bool hasId, ZDOID id)
    {
        return hasId ? $"zdo {id}" : $"obj {target.GetInstanceID().ToString(CultureInfo.InvariantCulture)}";
    }

    private static void WarnFullOnce(string mod, string label)
    {
        if (_fullWarned)
        {
            {
                if (CoreLog.Due("Entry.WarnFullOnce:220", CoreLog.Brief))
                {
                    ModLog.Every("Entry.WarnFullOnce:220", CoreLog.Brief, "Entry.WarnFullOnce: returns (line 220)");
                }

                return;
            }
        }

        _fullWarned = true;
        ModLog.Warn(
            $"FlightRecorder: already {MaxTracked} objects tracked - {mod} / {label} and later ones are not recorded " +
            $"(untrack objects you no longer need)");
    }

    // ---- sampling (main thread)
    // -----------------------------------------------------------------------------------------------------

    /// <summary>Every frame from Plugin.Update: counts the frame, samples when due, writes queued dumps.</summary>
    internal static void Tick()
    {
        if (CoreLog.Due("Entry.Tick", CoreLog.Brief))
        {
            ModLog.Every("Entry.Tick", CoreLog.Brief, "Entry.Tick()");
        }

        if (!_started)
        {
            {
                if (CoreLog.Due("Entry.Tick:235", CoreLog.Brief))
                {
                    ModLog.Every("Entry.Tick:235", CoreLog.Brief, "Entry.Tick: returns (line 235)");
                }

                return;
            }
        }

        _frames++;
        double now = Now;
        if (now >= _next)
        {
            _next = now + Interval();
            try
            {
                Sample(now);
            }
            catch (Exception e) // last resort: the recorder must never break KydlCore's Update
            {
                WarnSoon($"FlightRecorder: a sample failed: {e}");
            }
        }

        DrainDumps(now);
    }

    private sealed class Entry
    {
        internal MonsterAI Ai;
        internal Character Character;
        internal Func<string> Facts;
        internal bool Gone;
        internal bool HasId;
        internal ZDOID Id;
        internal string Label;
        internal Vector3 LastPos;
        internal double LastTime = -1;
        internal string Mod;
        internal Component Target;
        internal ZNetView View;
    }
}
