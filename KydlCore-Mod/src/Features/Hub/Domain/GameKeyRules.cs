// GameKeyRules.cs - The game's own controls that a mod's key can get in the way of.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>One control of the game (ZInput button): its name in the game, what it does and where it acts.</summary>
internal sealed class GameKey
{
    internal GameKey(string button, string label, string situation = null)
    {
        CoreLog.Every("GameKey.GameKey", CoreLog.Brief, $"GameKey.GameKey({button})");
        Button = button;
        Label = label;
        Situation = situation;
    }

    /// <summary>The name the game uses for the control ("Hide").</summary>
    internal string Button { get; }

    /// <summary>What the player reads ("Put weapon away").</summary>
    internal string Label { get; }

    /// <summary>Null = it acts whenever the player walks around; else the one situation it acts in.</summary>
    internal string Situation { get; }
}

/// <summary>The list of the game's keyboard and mouse controls, and which key each one is set to.</summary>
internal static class GameKeyRules
{
    /// <summary>The name shown for the game.</summary>
    internal const string GameName = "Valheim";

    /// <summary>The game's Use control: a key can hold it back (KyKey.BlockingVanillaUse).</summary>
    internal const string Use = "Use";

    /// <summary>
    ///     A control that only acts in a menu, on the map or in the chat; a mod's key does not act there.
    /// </summary>
    internal const string Menus = "menus";

    private const string Building = "building";
    private const string Keyboard = "<Keyboard>";
    private const string Mouse = "<Mouse>";
    private const int DeviceAndButton = 2;

    // buttons whose key has another name
    private static readonly Dictionary<string, string> OtherNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["leftButton"] = "Mouse0",
        ["rightButton"] = "Mouse1",
        ["middleButton"] = "Mouse2",
        ["backButton"] = "Mouse3",
        ["forwardButton"] = "Mouse4",
        ["leftCtrl"] = "LeftControl",
        ["rightCtrl"] = "RightControl",
        ["enter"] = "Return",
        ["numpadEnter"] = "KeypadEnter",
        ["printScreen"] = "Print",
        ["contextMenu"] = "Menu"
    };

    /// <summary>Every control that is compared, in the order the game lists them.</summary>
    internal static readonly GameKey[] All =
    {
        new("Forward", "Forward"),
        new("Left", "Left"),
        new("Backward", "Backward"),
        new("Right", "Right"),
        new("Jump", "Jump"),
        new("Crouch", "Crouch"),
        new("Run", "Run"),
        new("ToggleWalk", "Walk / run"),
        new("AutoRun", "Auto run"),
        new("Sit", "Sit"),
        new("AltDodge", "Dodge"),
        new(Use, Use),
        new("Attack", "Attack"),
        new("SecondaryAttack", "Secondary attack"),
        new("Block", "Block"),
        new("Hide", "Put weapon away"),
        new("GP", "Forsaken power"),
        new("Inventory", "Inventory"),
        new("Map", "Map"),
        new("AutoPickup", "Auto pickup"),
        new("OpenRadial", "Radial menu"),
        new("OpenEmote", "Emotes"),
        new("Console", "Console"),
        new("Chat", "Chat"),
        new("Hotbar1", "Hotbar 1"),
        new("Hotbar2", "Hotbar 2"),
        new("Hotbar3", "Hotbar 3"),
        new("Hotbar4", "Hotbar 4"),
        new("Hotbar5", "Hotbar 5"),
        new("Hotbar6", "Hotbar 6"),
        new("Hotbar7", "Hotbar 7"),
        new("Hotbar8", "Hotbar 8"),
        new("BuildMenu", "Build menu", Building),
        new("Remove", "Remove piece", Building),
        new("AltPlace", "Free placement", Building),
        new("MapZoomIn", "Map zoom in", Menus),
        new("MapZoomOut", "Map zoom out", Menus),
        new("TabLeft", "Previous tab", Menus),
        new("TabRight", "Next tab", Menus),
        new("ScrollChatUp", "Scroll chat up", Menus),
        new("ScrollChatDown", "Scroll chat down", Menus)
    };

    /// <summary>
    ///     The key a control of the game is set to. The game writes it as device and button
    ///     ("&lt;Keyboard&gt;/leftCtrl"); most buttons have the name of the key, the rest is in a short list. Expected
    ///     outcome: the key's name; null for a control without a key and for a gamepad.
    /// </summary>
    /// <param name="setting">What the game has for the control.</param>
    /// <param name="keys">The names of all keys.</param>
    internal static string KeyOf(string setting, IReadOnlyCollection<string> keys)
    {
        string[] parts = (setting ?? string.Empty).Split('/');
        string button = parts[parts.Length - 1];
        bool usable = parts.Length == DeviceAndButton && (parts[0] == Keyboard || parts[0] == Mouse);
        string wanted = OtherNames.TryGetValue(button, out string other) ? other : NameOfKey(button);
        string key = usable
            ? keys.FirstOrDefault(k => string.Equals(k, wanted, StringComparison.OrdinalIgnoreCase))
            : null;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"GameKeyRules.KeyOf({setting}): returns {key ?? "no key"}");
        }

        return key;
    }

    // "1" is the key Alpha1, "numpad1" is Keypad1
    private static string NameOfKey(string button)
    {
        string name = button.Length == 1 && char.IsDigit(button[0])
            ? "Alpha" + button
            : button.Replace("numpad", "Keypad").Replace("Numpad", "Keypad");
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"GameKeyRules.NameOfKey({button}): returns {name}");
        }

        return name;
    }
}
