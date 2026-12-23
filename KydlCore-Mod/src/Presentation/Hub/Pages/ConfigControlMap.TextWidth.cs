// ConfigControlMap.TextWidth.cs - how wide the text box of a setting is

using System;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Presentation.Hub.Pages;

internal static partial class ConfigControlMap
{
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
}
