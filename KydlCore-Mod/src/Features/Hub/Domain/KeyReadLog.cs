// KeyReadLog.cs - KydlCore 1.3.0 (user 2026-12-19): which plugins read the same key in the same frame (the pure part
// of the key observer). Reading a key is not the same as acting on it, so a pair found here is a hint, not a proof.
// Each read carries the situation it came from (the game class whose method ran it), so two reads in different
// situations are not a pair.

using System;
using System.Collections.Generic;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>
///     Two plugins that read the same key down in one frame, with the situation of each read (null = unknown).
/// </summary>
internal sealed class ObservedClash
{
    internal ObservedClash(string key, string modA, string modB, string contextA, string contextB)
    {
        CoreLog.Every("ObservedClash.ObservedClash", CoreLog.Brief, $"ObservedClash.ObservedClash({key})");
        Key = key;
        ModA = modA;
        ModB = modB;
        ContextA = string.IsNullOrEmpty(contextA) ? null : contextA;
        ContextB = string.IsNullOrEmpty(contextB) ? null : contextB;
    }

    /// <summary>The key's name (KeyCode).</summary>
    internal string Key { get; }

    /// <summary>The plugin that sorts first.</summary>
    internal string ModA { get; }

    /// <summary>The other plugin.</summary>
    internal string ModB { get; }

    /// <summary>The game class the first plugin's read ran in; null = from its own update loop / unknown.</summary>
    internal string ContextA { get; }

    /// <summary>The same for the second plugin.</summary>
    internal string ContextB { get; }

    /// <summary>
    ///     The line the observer stores: "Key|ModA|ModB|ContextA|ContextB" (an unknown context is empty).
    /// </summary>
    internal string Line => Key + "|" + ModA + "|" + ModB + "|" + ContextA + "|" + ContextB;
}

/// <summary>Collects the plugins that read a key down per frame and reports each pair once.</summary>
internal sealed class KeyReadLog
{
    private readonly HashSet<string> _known = new();
    private readonly Dictionary<string, List<Reader>> _readers = new();
    private int _frame = -1;

    /// <summary>
    ///     A plugin read <paramref name="key" /> down in <paramref name="frame" /> from <paramref name="context" />. A
    ///     pair counts only when at least one of the two is ours and the reads can be the same situation (one is
    ///     unknown, or both name the same). Expected outcome: the pairs seen for the first time (empty when the plugin
    ///     is alone, the pair is known or the situations differ).
    /// </summary>
    internal List<ObservedClash> Record(int frame, string key, string mod, string context, bool ours)
    {
        var found = new List<ObservedClash>();
        if (frame != _frame)
        {
            _frame = frame;
            _readers.Clear();
        }

        if (!_readers.TryGetValue(key, out List<Reader> list))
        {
            list = new List<Reader>();
            _readers[key] = list;
        }

        if (!list.Exists(r => r.Mod == mod))
        {
            var reader = new Reader(mod, context, ours);
            foreach (Reader other in list)
            {
                ObservedClash clash = ClashOf(key, other, reader);
                if (clash != null && _known.Add(clash.Line))
                {
                    found.Add(clash);
                }
            }

            list.Add(reader);
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyReadLog.Record", CoreLog.Brief,
                $"KeyReadLog.Record({key}, {mod}, {context ?? "no context"}): returns {found.Count} new pair(s)");
        }

        return found;
    }

    /// <summary>
    ///     Expected outcome: true when one of both is a KydlDev mod and they read keys in the same situation (none =
    ///     always).
    /// </summary>
    private static bool Meet(Reader other, Reader reader)
    {
        bool together = other.Context == null || reader.Context == null || other.Context == reader.Context;
        bool meet = together && (other.Ours || reader.Ours);
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyReadLog.Meet", CoreLog.Brief,
                $"KeyReadLog.Meet({other.Mod}, {reader.Mod}): returns {meet}");
        }

        return meet;
    }

    /// <summary>
    ///     Expected outcome: the pair in alphabetical order, or null when none of both is a KydlDev mod or they read
    ///     the key in different situations.
    /// </summary>
    private static ObservedClash ClashOf(string key, Reader other, Reader reader)
    {
        ObservedClash clash = null;
        if (Meet(other, reader))
        {
            bool otherFirst = string.CompareOrdinal(other.Mod, reader.Mod) <= 0;
            Reader first = otherFirst ? other : reader;
            Reader second = otherFirst ? reader : other;
            clash = new ObservedClash(key, first.Mod, second.Mod, first.Context, second.Context);
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyReadLog.ClashOf", CoreLog.Brief,
                $"KeyReadLog.ClashOf({key}, {other.Mod}, {reader.Mod}): returns {clash?.Line ?? "none"}");
        }

        return clash;
    }

    /// <summary>
    ///     Marks a stored line as known, so it is not reported again. Expected outcome: true for a new line.
    /// </summary>
    internal bool Remember(string line)
    {
        bool added = _known.Add(line ?? string.Empty);
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyReadLog.Remember", CoreLog.Brief, $"KeyReadLog.Remember({line}): returns {added}");
        }

        return added;
    }

    /// <summary>
    ///     A stored line back to its pair ("Key|A|B" or "Key|A|B|ContextA|ContextB"). Expected outcome: null for any
    ///     other line.
    /// </summary>
    internal static ObservedClash Parse(string line)
    {
        const int plainParts = 3;
        const int partsWithContexts = 5;
        string[] p = (line ?? string.Empty).Split('|');
        bool withContexts = p.Length == partsWithContexts;
        bool ok = (withContexts || p.Length == plainParts) && Array.IndexOf(p, string.Empty, 0, plainParts) < 0;
        ObservedClash clash = null;
        if (ok)
        {
            string contextA = withContexts ? p[plainParts] : null;
            string contextB = withContexts ? p[plainParts + 1] : null;
            clash = new ObservedClash(p[0], p[1], p[plainParts - 1], contextA, contextB);
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyReadLog.Parse", CoreLog.Brief,
                $"KeyReadLog.Parse({line}): returns {(clash == null ? "null" : clash.Line)}");
        }

        return clash;
    }

    private sealed class Reader
    {
        internal Reader(string mod, string context, bool ours)
        {
            CoreLog.Every("KeyReadLog.Reader", CoreLog.Brief, $"KeyReadLog.Reader({mod}, ours {ours})");
            Mod = mod;
            Context = context;
            Ours = ours;
        }

        internal string Mod { get; }
        internal string Context { get; }
        internal bool Ours { get; }
    }
}
