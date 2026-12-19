// KeyReadLog.cs - KydlCore 1.3.0 (user 2026-12-19): which plugins read the same key in the same frame (the pure part
// of the key observer). Reading a key is not the same as acting on it, so a pair found here is a hint, not a proof.

using System;
using System.Collections.Generic;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>Two plugins that read the same key down in one frame.</summary>
internal sealed class ObservedClash
{
    internal ObservedClash(string key, string modA, string modB)
    {
        CoreLog.Every("ObservedClash.ObservedClash", CoreLog.Brief, $"ObservedClash.ObservedClash({key})");
        Key = key;
        ModA = modA;
        ModB = modB;
    }

    /// <summary>The key's name (KeyCode).</summary>
    internal string Key { get; }

    /// <summary>The plugin that sorts first.</summary>
    internal string ModA { get; }

    /// <summary>The other plugin.</summary>
    internal string ModB { get; }

    /// <summary>The line the observer stores: "Key|ModA|ModB".</summary>
    internal string Line => Key + "|" + ModA + "|" + ModB;
}

/// <summary>Collects the plugins that read a key down per frame and reports each pair once.</summary>
internal sealed class KeyReadLog
{
    private readonly HashSet<string> _known = new();
    private readonly Dictionary<string, List<string>> _readers = new();
    private int _frame = -1;

    /// <summary>
    ///     A plugin read <paramref name="key" /> down in <paramref name="frame" />. Expected outcome: the pairs seen
    ///     for the first time (empty when the plugin is alone in that frame or the pair is known).
    /// </summary>
    internal List<ObservedClash> Record(int frame, string key, string mod)
    {
        var found = new List<ObservedClash>();
        if (frame != _frame)
        {
            _frame = frame;
            _readers.Clear();
        }

        if (!_readers.TryGetValue(key, out List<string> list))
        {
            list = new List<string>();
            _readers[key] = list;
        }

        if (!list.Contains(mod))
        {
            foreach (string other in list)
            {
                bool otherFirst = string.CompareOrdinal(other, mod) <= 0;
                var clash = new ObservedClash(key, otherFirst ? other : mod, otherFirst ? mod : other);
                if (_known.Add(clash.Line))
                {
                    found.Add(clash);
                }
            }

            list.Add(mod);
        }

        if (CoreLog.On)
        {
            CoreLog.Every("KeyReadLog.Record", CoreLog.Brief,
                $"KeyReadLog.Record({key}, {mod}): returns {found.Count} new pair(s)");
        }

        return found;
    }

    /// <summary>Marks a stored line as known, so it is not reported again. Expected outcome: true for a new line.</summary>
    internal bool Remember(string line)
    {
        bool added = _known.Add(line ?? string.Empty);
        if (CoreLog.On)
        {
            CoreLog.Every("KeyReadLog.Remember", CoreLog.Brief, $"KeyReadLog.Remember({line}): returns {added}");
        }

        return added;
    }

    /// <summary>A stored line back to its pair. Expected outcome: null for a line that is not "Key|A|B".</summary>
    internal static ObservedClash Parse(string line)
    {
        string[] parts = (line ?? string.Empty).Split('|');
        ObservedClash clash = parts.Length == 3 && parts[0].Length > 0 && parts[1].Length > 0 && parts[2].Length > 0
            ? new ObservedClash(parts[0], parts[1], parts[2])
            : null;
        if (CoreLog.On)
        {
            CoreLog.Every("KeyReadLog.Parse", CoreLog.Brief,
                $"KeyReadLog.Parse({line}): returns {(clash == null ? "null" : clash.Line)}");
        }

        return clash;
    }
}
