// KeyHintRules.cs - D-176: the game-free decisions of the KyKeyHints panels (unit tested): which game button's GAMEPAD
// binding a r

using System;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>
///     D-176: the game-free decisions of the KyKeyHints panels (unit tested): which game button's GAMEPAD binding a row
///     shows, and the text of a gamepad row in the game's own format ("$hud_rotate &lt;mspace=0.6em&gt;
///     $KEY_Block&lt;/mspace&gt;" in KeyHints.SetGamePadBindings).
/// </summary>
internal static class KeyHintRules
{
    /// <summary>The game's prefix of a gamepad binding ("Use" -> "JoyUse").</summary>
    internal const string JoyPrefix = "Joy";

    /// <summary>
    ///     The binding name whose gamepad key the row shows: the row's own gamepad button, else its game button; a name
    ///     that already starts with "Joy" is kept. null = the row has no gamepad button (a mod key only): the gamepad
    ///     side shows the keyboard key.
    /// </summary>
    internal static string PadBinding(string button, string gamepadButton)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(
                $"KeyHintRules.PadBinding(button={CoreLog.Shown(button)}, " +
                $"gamepadButton={CoreLog.Shown(gamepadButton)})");
        }

        string name = !string.IsNullOrWhiteSpace(gamepadButton) ? gamepadButton.Trim() : (button ?? "").Trim();
        string prefixed = name.StartsWith(JoyPrefix, StringComparison.Ordinal) ? name : JoyPrefix + name;
        string result = name.Length == 0 ? null : prefixed;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeyHintRules.PadBinding: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <summary>
    ///     The text of one gamepad row: what the key does, then the key glyph in the game's monospace span. Never null.
    /// </summary>
    internal static string PadRowText(string hint, string glyph)
    {
        string result = $"{hint ?? ""} <mspace=0.6em> {glyph ?? ""}</mspace>";
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeyHintRules.PadRowText: returns {CoreLog.Shown(result)}");
        }

        return result;
    }
}
