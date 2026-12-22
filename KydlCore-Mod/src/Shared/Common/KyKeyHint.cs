// KyKeyHint.cs - One line of a panel: a key and what it does (KydlCore 1.2.0, D-104)

using System;
using BepInEx.Configuration;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>One line of a <see cref="KyKeyHints" /> panel: a key and what it does (KydlCore 1.2.0, D-104).</summary>
public sealed class KyKeyHint
{
    /// <summary>
    ///     A game button ("Attack", "SecondaryAttack", "Block", "Use" ...): its bound key is shown. Ignored when
    ///     <see cref="Key" /> is set.
    /// </summary>
    public string Button { get; set; } = "";

    /// <summary>
    ///     The game button whose GAMEPAD binding the gamepad side of the panel shows (same names as
    ///     <see cref="Button" />:
    ///     "Use", "SecondaryAttack" ...;
    ///     D-176). Empty = the gamepad binding of <see cref="Button" />; a row with only a <see cref="Key" /> and no
    ///     gamepad button shows its keyboard key there.
    /// </summary>
    public string GamepadButton { get; set; } = "";

    /// <summary>What the key does, as shown next to it (English, rule 15).</summary>
    public string Hint { get; set; } = "";

    /// <summary>A mod's own key setting: its current key is shown (follows the setting live).</summary>
    public ConfigEntry<KeyCode> Key { get; set; }

    /// <summary>
    ///     A mod's own <see cref="KyKey" /> (key with the keys held with it): its current <see cref="KyKey.Label" /> is
    ///     shown and follows the setting live. Used instead of <see cref="Key" />, which only holds a plain KeyCode.
    ///     Ignored when <see cref="Key" /> is set.
    /// </summary>
    public KyKey Shortcut { get; set; }

    /// <summary>
    ///     D-177: a gamepad combo of the mod (hold LT + LB and press ...): its glyphs are shown on the gamepad side
    ///     instead of <see cref="GamepadButton" />.
    /// </summary>
    public KyPadCombo PadCombo { get; set; }

    /// <summary>
    ///     Says whether the row is shown (null = always). Read when the panel is built: call
    ///     <see cref="KyKeyHints.Redraw" /> after what it reads has changed.
    /// </summary>
    public Func<bool> Visible { get; set; }
}
