// KnownKeys.cs - KydlCore 1.3.0 (user 2026-12-19): keys of other mods that are written into their code, not into a
// config entry, so the key scan cannot find them. Listed by hand; only a loaded plugin's entries are used.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>A fixed key of another mod: what it reacts to and in which situation.</summary>
internal sealed class KnownKey
{
    internal KnownKey(string guid, string modName, string what, string text, string context)
    {
        CoreLog.Every("KnownKey.KnownKey", CoreLog.Brief, $"KnownKey.KnownKey({guid}, {text})");
        Guid = guid;
        ModName = modName;
        What = what;
        Text = text;
        Context = context;
    }

    /// <summary>The plugin GUID the entry belongs to; the entry only counts while that plugin is loaded.</summary>
    internal string Guid { get; }

    /// <summary>The name the window shows.</summary>
    internal string ModName { get; }

    /// <summary>What the key does, shown as the "key" of the row.</summary>
    internal string What { get; }

    /// <summary>The shortcut as a compare text (the game's default Use key is E).</summary>
    internal string Text { get; }

    /// <summary>The situation it acts in (null = everywhere); see <see cref="KeyOwner.Context" />.</summary>
    internal string Context { get; }
}

/// <summary>The hand-written list of fixed keys; extend it when a mod is found that reads a key in code.</summary>
internal static class KnownKeys
{
    /// <summary>"stations": a smelter, kiln, furnace or fermenter; the situation a Shift + Use press acts in.</summary>
    internal const string Stations = "stations";

    private static readonly KnownKey[] All =
    {
        // Digi's Shift Fill From Storage 1.0.2: hold Shift and use a smelter-type station (README, 2026-12-19)
        new("digi.valheim.shiftfillfromstorage", "Shift Fill From Storage", "Shift + Use on a station", "Shift+E",
            Stations)
    };

    /// <summary>
    ///     The entries of one plugin: the built-in ones plus those of the player's own list (<paramref name="extra" />,
    ///     parsed by <see cref="Parse" />). Expected outcome: a list, empty for a plugin that has none.
    /// </summary>
    internal static List<KnownKey> For(string guid, IEnumerable<KnownKey> extra)
    {
        var found = All.Concat(extra ?? Enumerable.Empty<KnownKey>())
            .Where(k => string.Equals(k.Guid, guid, StringComparison.OrdinalIgnoreCase)).ToList();
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KnownKeys.For", CoreLog.Brief, $"KnownKeys.For({guid}): returns {found.Count} key(s)");
        }

        return found;
    }

    /// <summary>
    ///     One line of the player's list: <c>guid | mod name | what it does | key | situation</c> (the situation may be
    ///     empty = everywhere). Expected outcome: null for a comment, an empty line or a line with fewer than four
    ///     parts.
    /// </summary>
    internal static KnownKey Parse(string line)
    {
        string text = (line ?? string.Empty).Trim();
        string[] p = text.Split('|').Select(x => x.Trim()).ToArray();
        bool usable = !text.StartsWith("#", StringComparison.Ordinal) && p.Length >= 4 &&
                      p.Take(4).All(x => x.Length > 0);
        string context = p.Length > 4 && p[4].Length > 0 ? p[4] : null;
        KnownKey key = usable ? new KnownKey(p[0], p[1], p[2], p[3], context) : null;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KnownKeys.Parse", CoreLog.Brief,
                $"KnownKeys.Parse({text}): returns {(key == null ? "null" : key.Text)}");
        }

        return key;
    }
}
