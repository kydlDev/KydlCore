// GameKeyTableTests.cs - The game controls that are compared: name in the game, name the player reads, situation.

using System.Linq;
using KydlCore.Features.Hub.Domain;

namespace KydlCore.Tests.Unit;

/// <summary>The game controls that are compared: name in the game, name the player reads, situation.</summary>
[TestFixture]
public class GameKeyTableTests
{
    // a wrong name in the first column is a control that is never compared, without any error
    private static readonly string[] Expected =
    {
        "Forward | Forward",
        "Left | Left",
        "Backward | Backward",
        "Right | Right",
        "Jump | Jump",
        "Crouch | Crouch",
        "Run | Run",
        "ToggleWalk | Walk / run",
        "AutoRun | Auto run",
        "Sit | Sit",
        "AltDodge | Dodge",
        "Use | Use",
        "Attack | Attack",
        "SecondaryAttack | Secondary attack",
        "Block | Block",
        "Hide | Put weapon away",
        "GP | Forsaken power",
        "Inventory | Inventory",
        "Map | Map",
        "AutoPickup | Auto pickup",
        "OpenRadial | Radial menu",
        "OpenEmote | Emotes",
        "Console | Console",
        "Chat | Chat",
        "Hotbar1 | Hotbar 1",
        "Hotbar2 | Hotbar 2",
        "Hotbar3 | Hotbar 3",
        "Hotbar4 | Hotbar 4",
        "Hotbar5 | Hotbar 5",
        "Hotbar6 | Hotbar 6",
        "Hotbar7 | Hotbar 7",
        "Hotbar8 | Hotbar 8",
        "BuildMenu | Build menu | building",
        "Remove | Remove piece | building",
        "AltPlace | Free placement | building",
        "MapZoomIn | Map zoom in | menus",
        "MapZoomOut | Map zoom out | menus",
        "TabLeft | Previous tab | menus",
        "TabRight | Next tab | menus",
        "ScrollChatUp | Scroll chat up | menus",
        "ScrollChatDown | Scroll chat down | menus"
    };

    [Test]
    public void All_HasEveryControl_WithItsNameAndSituation()
    {
        string[] shown = GameKeyRules.All.Select(k =>
            k.Situation == null ? $"{k.Button} | {k.Label}" : $"{k.Button} | {k.Label} | {k.Situation}").ToArray();

        Assert.That(shown, Is.EqualTo(Expected));
    }

    [TestCase("<Keyboard>/numpadEnter", "KeypadEnter")]
    [TestCase("<Keyboard>/enter", "Return")]
    public void KeyOf_KnowsTheKeysWithAnotherName(string setting, string key)
    {
        Assert.That(GameKeyRules.KeyOf(setting, new[] { "KeypadEnter", "Return" }), Is.EqualTo(key));
    }
}
