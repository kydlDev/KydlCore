using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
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
        return Math.Max(0.25, Math.Min(10.0, ModSettings.FlightSampleSeconds.Value));
    }

    private static double Window()
    {
        return Math.Max(30, Math.Min(600, ModSettings.FlightWindowSeconds.Value));
    }

    private static int Capacity()
    {
        return Math.Max(2, Math.Min(2400, (int)Math.Ceiling(Window() / Interval()) + 1));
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
            bool returnedAt106 = _started;
            if (CoreLog.Due("Entry.Start:106", 2d))
            {
                ModLog.Every("Entry.Start:106", 2d, $"Entry.Start: returns {CoreLog.Shown(returnedAt106)} (line 106)");
            }

            return returnedAt106;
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
        if (CoreLog.Due("Entry.Track", 2d))
        {
            ModLog.Every("Entry.Track", 2d,
                $"Entry.Track(mod={CoreLog.Shown(mod)}, target={CoreLog.Shown(target)}, " +
                $"label={CoreLog.Shown(label)}, facts={CoreLog.Shown(facts)})");
        }

        if (!_started || target == null)
        {
            {
                bool returnedAt134 = _started && target != null;
                if (CoreLog.Due("Entry.Track:134", 2d))
                {
                    ModLog.Every("Entry.Track:134", 2d,
                        $"Entry.Track: returns {CoreLog.Shown(returnedAt134)} (line 134)");
                }

                return returnedAt134;
            }
        }

        ZNetView view = target.GetComponentInParent<ZNetView>();
        bool hasId = view != null && view.IsValid();
        ZDOID id = IdOf(view, hasId);
        string key = Key(target, hasId, id);
        lock (Gate)
        {
            if (!Entries.TryGetValue(key, out Entry e))
            {
                if (Entries.Count >= MaxTracked)
                {
                    WarnFullOnce(mod.Name, label);
                    {
                        bool returnedAt148 = Entries.ContainsKey(key);
                        if (CoreLog.Due("Entry.Track:148", 2d))
                        {
                            ModLog.Every("Entry.Track:148", 2d,
                                $"Entry.Track: returns {CoreLog.Shown(returnedAt148)} (line 148)");
                        }

                        return returnedAt148;
                    }
                }

                e = new Entry();
                Entries[key] = e;
            }

            e.Target = target;
            e.Character = target.GetComponentInParent<Character>();
            e.Ai = target.GetComponentInParent<MonsterAI>();
            e.View = view;
            e.Id = id;
            e.HasId = hasId;
            e.Facts = facts;
            e.Mod = mod.Name;
            e.Label = LabelOf(label, target);
            e.Gone = false;
            e.LastTime = -1;
            _book.Start(key, e.Mod, e.Label, Now);
            _book.Note(new FlightNote(Now, e.Mod, $"tracking {e.Label} ({key})"));
            {
                bool returnedAt168 = _book.IsTracked(key);
                if (CoreLog.Due("Entry.Track:168", 2d))
                {
                    ModLog.Every("Entry.Track:168", 2d,
                        $"Entry.Track: returns {CoreLog.Shown(returnedAt168)} (line 168)");
                }

                return returnedAt168;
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
        if (CoreLog.On)
        {
            ModLog.Verbose($"Entry.Untrack(target={CoreLog.Shown(target)})");
        }

        if (target == null)
        {
            {
                bool returnedAt178 = target != null;
                if (CoreLog.On)
                {
                    ModLog.Verbose($"Entry.Untrack: returns {CoreLog.Shown(returnedAt178)} (line 178)");
                }

                return returnedAt178;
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
                bool returnedAt199 = removed;
                if (CoreLog.On)
                {
                    ModLog.Verbose($"Entry.Untrack: returns {CoreLog.Shown(returnedAt199)} (line 199)");
                }

                return returnedAt199;
            }
        }
    }

    /// <summary>A line on the timeline (any thread). Returns whether it was stored.</summary>
    internal static bool Note(string source, string text)
    {
        if (CoreLog.Due("Entry.Note", 2d))
        {
            ModLog.Every("Entry.Note", 2d, $"Entry.Note(source={CoreLog.Shown(source)}, text={CoreLog.Shown(text)})");
        }

        lock (Gate)
        {
            {
                bool returnedAt209 = _book != null && _book.Note(new FlightNote(Now, source, text)) > 0;
                if (CoreLog.Due("Entry.Note:209", 2d))
                {
                    ModLog.Every("Entry.Note:209", 2d,
                        $"Entry.Note: returns {CoreLog.Shown(returnedAt209)} (line 209)");
                }

                return returnedAt209;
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
                if (CoreLog.Due("Entry.WarnFullOnce:220", 2d))
                {
                    ModLog.Every("Entry.WarnFullOnce:220", 2d, "Entry.WarnFullOnce: returns (line 220)");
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
    [SuppressMessage("Major Code Smell", "S1696:NullReferenceException should not be caught",
        Justification =
            "The value comes from a game or config object that can go away while it is read; one null check cannot " +
            "cover the whole chain, and the failure is logged")]
    internal static void Tick()
    {
        if (CoreLog.Due("Entry.Tick", 2d))
        {
            ModLog.Every("Entry.Tick", 2d, "Entry.Tick()");
        }

        if (!_started)
        {
            {
                if (CoreLog.Due("Entry.Tick:235", 2d))
                {
                    ModLog.Every("Entry.Tick:235", 2d, "Entry.Tick: returns (line 235)");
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
            catch (NullReferenceException e)
            {
                WarnSoon($"FlightRecorder: a sample failed (an object went away while it was read): {e.Message}");
            }
            catch (Exception e) // last resort: the recorder must never break KydlCore's Update
            {
                WarnSoon($"FlightRecorder: a sample failed: {e}");
            }
        }

        DrainDumps(now);
    }

    private static void Sample(double now)
    {
        if (CoreLog.Due("Entry.Sample", 2d))
        {
            ModLog.Every("Entry.Sample", 2d, $"Entry.Sample(now={CoreLog.Shown(now)})");
        }

        List<KeyValuePair<string, Entry>> list;
        lock (Gate)
        {
            int cap = Capacity();
            if (cap != _capacity)
            {
                Rebuild(cap, now);
            }

            list = new List<KeyValuePair<string, Entry>>(Entries);
        }

        double fps = now > _lastEnv ? _frames / (now - _lastEnv) : 0;
        _frames = 0;
        _lastEnv = now;
        string env = FlightSampler.Environment(fps, list.Count);
        var samples = new List<KeyValuePair<string, FlightSample>>(list.Count);
        var gone = new List<KeyValuePair<string, string>>();
        foreach (KeyValuePair<string, Entry> kv in list)
        {
            if (TrySample(kv.Value, now, out FlightSample s))
            {
                samples.Add(new KeyValuePair<string, FlightSample>(kv.Key, s));
            }
            else if (!kv.Value.Gone)
            {
                kv.Value.Gone = true;
                gone.Add(new KeyValuePair<string, string>(kv.Key, kv.Value.Mod));
            }
        }

        Store(now, env, samples, gone);
    }

    private static void Store(double now, string env, List<KeyValuePair<string, FlightSample>> samples,
        List<KeyValuePair<string, string>> gone)
    {
        if (CoreLog.Due("Entry.Store", 2d))
        {
            ModLog.Every("Entry.Store", 2d,
                $"Entry.Store(now={CoreLog.Shown(now)}, samples={samples.Count}, gone={gone.Count})");
        }

        lock (Gate)
        {
            _book.Env(new FlightNote(now, "env", env));
            foreach (KeyValuePair<string, FlightSample> s in samples)
            {
                _book.Add(s.Key, s.Value);
            }

            foreach (KeyValuePair<string, string> g in gone)
            {
                _book.MarkGone(g.Key, now);
                _book.Note(new FlightNote(now, g.Value, $"gone: {g.Key} (no object and no saved data left)"));
            }

            if (_book.Prune(now, GoneKeepSeconds) > 0)
            {
                var dropped = new List<string>();
                foreach (KeyValuePair<string, Entry> kv in Entries)
                {
                    if (!_book.IsTracked(kv.Key))
                    {
                        dropped.Add(kv.Key);
                    }
                }

                foreach (string k in dropped)
                {
                    Entries.Remove(k);
                }
            }
        }
    }

    // A changed window or interval (KydlTools) starts a fresh recording; the tracked objects stay tracked.
    private static void Rebuild(int capacity, double now)
    {
        if (CoreLog.Due("Entry.Rebuild", 2d))
        {
            ModLog.Every("Entry.Rebuild", 2d,
                $"Entry.Rebuild(capacity={CoreLog.Shown(capacity)}, now={CoreLog.Shown(now)})");
        }

        _capacity = capacity;
        _book = new FlightBook(capacity, NotesKept, capacity);
        foreach (KeyValuePair<string, Entry> kv in Entries)
        {
            _book.Start(kv.Key, kv.Value.Mod, kv.Value.Label, now);
        }

        _book.Note(new FlightNote(now, "KydlCore",
            $"recording restarted: window {Window()} s, sample " +
            $"every {Interval().ToString("0.##", CultureInfo.InvariantCulture)} s"));
    }

    private static bool TrySample(Entry e, double now, out FlightSample sample)
    {
        if (CoreLog.Due("Entry.TrySample", 2d))
        {
            ModLog.Every("Entry.TrySample", 2d, $"Entry.TrySample(e={CoreLog.Shown(e)}, now={CoreLog.Shown(now)})");
        }

        if (e.Target != null) // Unity's check: false once the object is destroyed or unloaded
        {
            Vector3 p = e.Target.transform.position;
            sample = new FlightSample(now, p.x, p.y, p.z, Speed(e, p, now),
                FlightSampler.Facts(e.Character, e.Ai, e.View, p) + FlightSampler.ModFacts(e.Facts));
            {
                bool returnedAt342 = sample.Time >= 0;
                if (CoreLog.Due("Entry.TrySample:342", 2d))
                {
                    ModLog.Every("Entry.TrySample:342", 2d,
                        $"Entry.TrySample: returns {CoreLog.Shown(returnedAt342)} (line 342)");
                }

                return returnedAt342;
            }
        }

        // not loaded any more: its saved data still says where it is (a far troll that froze in an unloaded zone,
        // 2026-11-05)
        ZDO zdo = e.HasId && ZDOMan.instance != null ? ZDOMan.instance.GetZDO(e.Id) : null;
        if (zdo != null)
        {
            Vector3 p = zdo.GetPosition();
            sample = new FlightSample(now, p.x, p.y, p.z, Speed(e, p, now), FlightSampler.UnloadedFacts(zdo, p));
            {
                bool returnedAt351 = sample.Time >= 0;
                if (CoreLog.Due("Entry.TrySample:351", 2d))
                {
                    ModLog.Every("Entry.TrySample:351", 2d,
                        $"Entry.TrySample: returns {CoreLog.Shown(returnedAt351)} (line 351)");
                }

                return returnedAt351;
            }
        }

        sample = default;
        {
            bool returnedAt355 = zdo != null;
            if (CoreLog.Due("Entry.TrySample:355", 2d))
            {
                ModLog.Every("Entry.TrySample:355", 2d,
                    $"Entry.TrySample: returns {CoreLog.Shown(returnedAt355)} (line 355)");
            }

            return returnedAt355;
        }
    }

    private static double Speed(Entry e, Vector3 p, double now)
    {
        if (CoreLog.Due("Entry.Speed", 2d))
        {
            ModLog.Every("Entry.Speed", 2d,
                $"Entry.Speed(e={CoreLog.Shown(e)}, p={CoreLog.Shown(p)}, now={CoreLog.Shown(now)})");
        }

        double speed = e.LastTime >= 0 && now > e.LastTime ? Vector3.Distance(p, e.LastPos) / (now - e.LastTime) : 0;
        e.LastPos = p;
        e.LastTime = now;
        {
            double returnedAt364 = speed;
            if (CoreLog.Due("Entry.Speed:364", 2d))
            {
                ModLog.Every("Entry.Speed:364", 2d, $"Entry.Speed: returns {CoreLog.Shown(returnedAt364)} (line 364)");
            }

            return returnedAt364;
        }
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
