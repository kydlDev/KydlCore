// FlightHost.Sampling.cs - the flight host sampling

using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Domain;
using UnityEngine;

namespace KydlCore.Features.Diagnostics.Infrastructure;

internal static partial class FlightHost
{
    private static void Sample(double now)
    {
        if (CoreLog.Due("Entry.Sample", CoreLog.Brief))
        {
            ModLog.Every("Entry.Sample", CoreLog.Brief, $"Entry.Sample(now={CoreLog.Shown(now)})");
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
            else
            {
                // no other case needs anything here
            }
        }

        Store(now, env, samples.ToArray(), gone.ToArray());
    }

    private static void Store(double now, string env, KeyValuePair<string, FlightSample>[] samples,
        KeyValuePair<string, string>[] gone)
    {
        if (CoreLog.Due("Entry.Store", CoreLog.Brief))
        {
            ModLog.Every("Entry.Store", CoreLog.Brief,
                $"Entry.Store(now={CoreLog.Shown(now)}, samples={samples.Length}, gone={gone.Length})");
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
        if (CoreLog.Due("Entry.Rebuild", CoreLog.Brief))
        {
            ModLog.Every("Entry.Rebuild", CoreLog.Brief,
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
        if (CoreLog.Due("Entry.TrySample", CoreLog.Brief))
        {
            ModLog.Every("Entry.TrySample", CoreLog.Brief,
                $"Entry.TrySample(e={CoreLog.Shown(e)}, now={CoreLog.Shown(now)})");
        }

        if (e.Target != null) // Unity's check: false once the object is destroyed or unloaded
        {
            Vector3 p = e.Target.transform.position;
            sample = new FlightSample(now, p.x, p.y, p.z, Speed(e, p, now),
                FlightSampler.Facts(e.Character, e.Ai, e.View, p) + FlightSampler.ModFacts(e.Facts));
            {
                bool trySample = sample.Time >= 0;
                if (CoreLog.Due("Entry.TrySample:342", CoreLog.Brief))
                {
                    ModLog.Every("Entry.TrySample:342", CoreLog.Brief,
                        $"Entry.TrySample: returns {CoreLog.Shown(trySample)} (line 342)");
                }

                return trySample;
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
                bool trySampleResult = sample.Time >= 0;
                if (CoreLog.Due("Entry.TrySample:351", CoreLog.Brief))
                {
                    ModLog.Every("Entry.TrySample:351", CoreLog.Brief,
                        $"Entry.TrySample: returns {CoreLog.Shown(trySampleResult)} (line 351)");
                }

                return trySampleResult;
            }
        }

        sample = default;
        {
            bool trySampleValue = zdo != null;
            if (CoreLog.Due("Entry.TrySample:355", CoreLog.Brief))
            {
                ModLog.Every("Entry.TrySample:355", CoreLog.Brief,
                    $"Entry.TrySample: returns {CoreLog.Shown(trySampleValue)} (line 355)");
            }

            return trySampleValue;
        }
    }

    private static double Speed(Entry e, Vector3 p, double now)
    {
        if (CoreLog.Due("Entry.Speed", CoreLog.Brief))
        {
            ModLog.Every("Entry.Speed", CoreLog.Brief,
                $"Entry.Speed(e={CoreLog.Shown(e)}, p={CoreLog.Shown(p)}, now={CoreLog.Shown(now)})");
        }

        double speed = e.LastTime >= 0 && now > e.LastTime ? Vector3.Distance(p, e.LastPos) / (now - e.LastTime) : 0;
        e.LastPos = p;
        e.LastTime = now;
        {
            double speedResult = speed;
            if (CoreLog.Due("Entry.Speed:364", CoreLog.Brief))
            {
                ModLog.Every("Entry.Speed:364", CoreLog.Brief,
                    $"Entry.Speed: returns {CoreLog.Shown(speedResult)} (line 364)");
            }

            return speedResult;
        }
    }
}
