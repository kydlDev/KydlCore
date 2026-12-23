// KeyTextRules.cs - A key that another mod keeps as plain text ("LeftShift + G") instead of a key setting.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>A key that another mod keeps as plain text ("LeftShift + G") instead of a key setting.</summary>
internal static class KeyTextRules
{
    private static readonly string[] NameParts = { "key", "bind", "shortcut" };

    private static readonly Dictionary<string, string> ShortNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Shift"] = "LeftShift",
        ["Ctrl"] = "LeftControl",
        ["Control"] = "LeftControl",
        ["Alt"] = "LeftAlt"
    };

    /// <summary>
    ///     The shortcut in a text setting. It only counts when the setting is named like a key and every part of the
    ///     text is the name of a key. Expected outcome: the compare text (<see cref="KyKeyRules.Key" />), null for any
    ///     other setting.
    /// </summary>
    /// <param name="name">The name of the setting.</param>
    /// <param name="value">Its text.</param>
    /// <param name="keys">The names of all keys.</param>
    internal static string Read(string name, string value, IReadOnlyCollection<string> keys)
    {
        bool named = NameParts.Any(p => (name ?? "").IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0);
        string[] parts = named
            ? (value ?? "").Split('+').Select(p => KeyName(p.Trim(), keys)).ToArray()
            : new string[0];
        string text = parts.Length > 0 && !parts.Contains(null)
            ? KyKeyRules.Key(parts[parts.Length - 1], parts.Take(parts.Length - 1))
            : null;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeyTextRules.Read({name}): returns {text ?? "no key"}");
        }

        return text;
    }

    private static string KeyName(string part, IReadOnlyCollection<string> keys)
    {
        string wanted = ShortNames.TryGetValue(part, out string full) ? full : part;
        string name = keys.FirstOrDefault(k => string.Equals(k, wanted, StringComparison.OrdinalIgnoreCase));
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeyTextRules.KeyName({part}): returns {name ?? "no key"}");
        }

        return name;
    }
}
