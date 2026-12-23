// KyMovedSettingRules.cs - Which old value of a moved setting is used (pure).

using System;
using System.Globalization;

namespace KydlCore.Core;

/// <summary>Which old value of a moved setting is used (KyMovedSettings, without BepInEx).</summary>
public static class KyMovedSettingRules
{
    private const int PairLength = 2;

    /// <summary>
    ///     The first of the (section, key) pairs whose text is there and can be read. Expected outcome: that text
    ///     without spaces around it, null when no pair has one; a section without a key at the end is passed over.
    /// </summary>
    public static string First(string[] sectionAndKey, Func<string, string, string> textOf, Func<string, bool> readable)
    {
        string first = null;
        for (int i = 0; first == null && i + 1 < sectionAndKey.Length; i += PairLength)
        {
            string text = textOf(sectionAndKey[i], sectionAndKey[i + 1])?.Trim();
            first = text != null && readable(text) ? text : null;
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyMovedSettingRules.First: returns {CoreLog.Shown(first)}");
        }

        return first;
    }

    /// <summary>Is the text a number (with a dot) from min to max, both included?</summary>
    public static bool IsNumberIn(string text, float min, float max)
    {
        bool number = float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) &&
                      value >= min && value <= max;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyMovedSettingRules.IsNumberIn: '{text}' in {min}..{max} = {number}");
        }

        return number;
    }
}
