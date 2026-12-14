// ErrorRules.cs - D-176 (user 2026-11-28: "this looks like hiding errors"): which error log lines belong to a KydlDev mod

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Features.Diagnostics.Domain;

/// <summary>
///     D-176 (user 2026-11-28: "this looks like hiding errors"): which error log lines belong to a KydlDev mod.
///     DrakesTestLab's noErrors only sees the lines of ONE log source, but an exception thrown by our code inside a
///     Unity callback is logged by the source "Unity Log" with our types in its stack. A line is ours when its source
///     is one of our mods, or when its text (message + stack) names a type of one of our mods ("GunPowdered."). Pure
///     C#: unit tested. Called from a log listener: it never logs itself.
/// </summary>
internal static class ErrorRules
{
    /// <summary>
    ///     Is this error line from one of <paramref name="mods" /> (their log source names / root namespaces)?
    /// </summary>
    internal static bool IsOurs(string source, string text, IEnumerable<string> mods)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose($"ErrorRules.IsOurs(source={source}, text={text}, mods={mods})");
        }

        bool ours = mods != null && mods.Any(m => !string.IsNullOrWhiteSpace(m)
                                                  && (string.Equals(source, m, StringComparison.OrdinalIgnoreCase) ||
                                                      NamesType(text, m)));
        {
            bool isOurs = ours;
            if (CoreLog.On)
            {
                CoreLog.Verbose($"ErrorRules.IsOurs: returns {isOurs} (line 22)");
            }

            return isOurs;
        }
    }

    private static bool IsNameChar(char c) => char.IsLetterOrDigit(c) || c == '_' || c == '.';

    private static bool IsTypeStart(char c) => char.IsUpper(c) || c == '_';

    /// <summary>
    ///     Does the text name a type of the namespace <paramref name="mod" /> ("GunPowdered.Features.X", not
    ///     "MyGunPowdered.X" or "GunPowdered.dll")?
    /// </summary>
    internal static bool NamesType(string text, string mod)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose($"ErrorRules.NamesType(text={text}, mod={mod})");
        }

        bool found = false;
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(mod))
        {
            bool namesType = found;
            if (CoreLog.On)
            {
                CoreLog.Verbose($"ErrorRules.NamesType: returns {namesType} (line 30)");
            }

            return namesType;
        }

        string token = mod + ".";
        int at = text.IndexOf(token, StringComparison.Ordinal);
        while (at >= 0 && !found)
        {
            char before = at == 0 ? ' ' : text[at - 1];
            int next = at + token.Length;
            bool start = !IsNameChar(before);
            bool type = next < text.Length && IsTypeStart(text[next]);
            found = start && type;
            at = text.IndexOf(token, at + 1, StringComparison.Ordinal);
        }

        {
            bool namesTypeResult = found;
            if (CoreLog.On)
            {
                CoreLog.Verbose($"ErrorRules.NamesType: returns {namesTypeResult} (line 42)");
            }

            return namesTypeResult;
        }
    }

    /// <summary>
    ///     The first line of an error text, cut to <paramref name="max" /> characters (the hook's answer stays short).
    ///     Never null.
    /// </summary>
    internal static string FirstLine(string text, int max)
    {
        string first = (text ?? "").Split('\n')[0].TrimEnd('\r');
        string result = first.Length <= max ? first : first.Substring(0, Math.Max(0, max)) + "...";
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"ErrorRules.FirstLine: {first.Length} char(s), max {max} -> {result.Length}");
        }

        return result;
    }
}
