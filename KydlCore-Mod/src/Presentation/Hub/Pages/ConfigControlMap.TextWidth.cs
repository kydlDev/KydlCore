// ConfigControlMap.TextWidth.cs - how wide the text box of a setting is

using System;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Presentation.Hub.Pages;

internal static partial class ConfigControlMap
{
    private const string WebhookName = "webhook url";
    private const float TextBoxMin = 360f;
    private const float TextBoxMax = 560f; // leaves room for the setting's name at the left
    private const float CharacterWidth = 8f; // the average is 7: capitals and digits are wider
    private const float TextBoxEdges = 24f;

    /// A recipe with four ingredients has about 60 characters and ran past the box (user 2026-12-23).
    internal static float TextWidth(string text)
    {
        int length = text == null ? 0 : text.Length;
        float width = Math.Min(TextBoxMax, Math.Max(TextBoxMin, length * CharacterWidth + TextBoxEdges));
        if (CoreLog.IsOn())
        {
            ModLog.Every("ConfigControlMap.TextWidth", CoreLog.Brief,
                $"ConfigControlMap.TextWidth: returns {width} ({length} characters)");
        }

        return width;
    }

    /// True for a setting that holds a Discord webhook address (by its name, or by what is in it).
    internal static bool IsWebhook(string key, string text)
    {
        bool webhook = Holds(key, WebhookName) || Holds(text, ModLog.WebhookPath);
        ModLog.Verbose($"ConfigControlMap.IsWebhook: '{key}', returns {webhook}");
        return webhook;
    }

    private static bool Holds(string text, string part)
    {
        bool holds = text != null && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"ConfigControlMap.Holds: '{part}', returns {holds}");
        }

        return holds;
    }

    /// The text without line breaks: a value in the config file is one line.
    internal static string OneLine(string text)
    {
        string line = (text ?? "").Replace("\r", "").Replace("\n", "");
        if (CoreLog.IsOn())
        {
            ModLog.Every("ConfigControlMap.OneLine", CoreLog.Brief,
                $"ConfigControlMap.OneLine: returns {line.Length} characters of {text?.Length ?? 0}");
        }

        return line;
    }
}
