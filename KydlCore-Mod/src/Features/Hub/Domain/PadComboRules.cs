// PadComboRules.cs - D-177 (user 2026-11-28: every keyboard action of a mod gets a gamepad way too, default "hold LT +
// LB and press

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>
///     D-177 (user 2026-11-28: every keyboard action of a mod gets a gamepad way too, default "hold LT + LB and press a
///     button"): the game-free decisions of <see cref="KydlCore.Common.KyPadCombo" />, unit tested. A combo setting is
///     game button names joined with '+': the last one is pressed, the others are held
///     ("JoyLTrigger+JoyLBumper+JoyDPadUp"); "None" or an empty text = no gamepad way.
/// </summary>
internal static class PadComboRules
{
    /// <summary>The setting text of "no gamepad combo".</summary>
    internal const string Off = "None";

    private static readonly Dictionary<string, string> Short = new(StringComparer.OrdinalIgnoreCase)
    {
        ["JoyLTrigger"] = "LT",
        ["JoyRTrigger"] = "RT",
        ["JoyLBumper"] = "LB",
        ["JoyRBumper"] = "RB",
        ["JoyButtonA"] = "A",
        ["JoyButtonB"] = "B",
        ["JoyButtonX"] = "X",
        ["JoyButtonY"] = "Y",
        ["JoyDPadUp"] = "D-pad up",
        ["JoyDPadDown"] = "D-pad down",
        ["JoyDPadLeft"] = "D-pad left",
        ["JoyDPadRight"] = "D-pad right",
        ["JoyBack"] = "Select / Back",
        ["JoyStart"] = "Start",
        ["JoyLStick"] = "L3",
        ["JoyRStick"] = "R3"
    };

    /// <summary>
    ///     Reads a combo setting. False (no held buttons, no press) for "None", an empty text or a single button;
    ///     spaces are ignored.
    /// </summary>
    internal static bool TryParse(string text, out string[] held, out string press)
    {
        var parts = new List<string>();
        foreach (string p in (text ?? "").Split('+'))
        {
            if (p.Trim().Length > 0)
            {
                parts.Add(p.Trim());
            }
        }

        bool off = parts.Count == 1 && string.Equals(parts[0], Off, StringComparison.OrdinalIgnoreCase);
        bool ok = !off && parts.Count >= 2;
        press = ok ? parts[parts.Count - 1] : null;
        held = ok ? parts.Take(parts.Count - 1).ToArray() : new string[0];
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(
                $"PadComboRules.TryParse('{text}'):" +
                $" {(ok ? $"hold {string.Join("+", held)}, press {press}" : "no combo")}");
        }

        return ok;
    }

    /// <summary>
    ///     The text two combos are compared by: the held buttons in a fixed order, then '>' and the pressed one
    ///     ("JoyLBumper+JoyLTrigger>JoyDPadUp"). null for no combo. The order of the held buttons does not matter
    ///     (holding LT + LB is holding LB + LT).
    /// </summary>
    internal static string Key(string text)
    {
        string result = TryParse(text, out string[] held, out string press)
            ? string.Join("+",
                  held.OrderBy(h => h, StringComparer.OrdinalIgnoreCase).Select(h => h.ToLowerInvariant())) + ">" +
              press.ToLowerInvariant()
            : null;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadComboRules.Key", CoreLog.Brief,
                $"PadComboRules.Key('{text}'): returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <summary>
    ///     Every pair of owners whose combos are the same (one line each, "A and B both use X"), in the order of
    ///     <paramref name="combos" />. Owners with no combo never clash. An empty list = no clash.
    /// </summary>
    internal static List<string> Clashes(KeyValuePair<string, string>[] combos)
    {
        var lines = new List<string>();
        var firstOwner = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; combos != null && i < combos.Length; i++)
        {
            string key = Key(combos[i].Value);
            if (key == null)
            {
                continue;
            }

            if (firstOwner.TryGetValue(key, out string other))
            {
                lines.Add($"{other} and {combos[i].Key} both use {Shown(combos[i].Value)}");
            }
            else
            {
                firstOwner[key] = combos[i].Key;
            }
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(
                $"PadComboRules.Clashes: {(combos == null ? 0 : combos.Length)} combo(s) -> {lines.Count} clash(es)");
        }

        return lines;
    }

    /// <summary>
    ///     A combo as people read it ("LT + LB + D-pad up"); "None" for no combo. Unknown button names are shown as
    ///     they are.
    /// </summary>
    internal static string Shown(string text)
    {
        string result = TryParse(text, out string[] held, out string press)
            ? string.Join(" + ", held.Concat(new[] { press }).Select(b => Short.TryGetValue(b, out string s) ? s : b))
            : Off;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadComboRules.Shown", CoreLog.Brief, $"PadComboRules.Shown('{text}'): returns '{result}'");
        }

        return result;
    }

    /// <summary>
    ///     The gamepad side of a key-hint row for a combo: the button glyphs joined with " + "; empty glyphs are left
    ///     out.
    /// </summary>
    internal static string JoinGlyphs(IReadOnlyList<string> glyphs)
    {
        string result = glyphs == null ? "" : string.Join(" + ", glyphs.Where(g => !string.IsNullOrEmpty(g)));
        if (CoreLog.IsOn())
        {
            CoreLog.Every("PadComboRules.JoinGlyphs", CoreLog.Brief,
                $"PadComboRules.JoinGlyphs: {(glyphs == null ? 0 : glyphs.Count)} glyph(s) -> '{result}'");
        }

        return result;
    }
}
