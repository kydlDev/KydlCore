// KeySharingRulesTests.cs - The game's own keys, keys that may also react, and when the conflict window closes.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Features.Hub.Domain;

namespace KydlCore.Tests.Unit;

/// <summary>The game's own keys, keys that may also react, and when the conflict window closes.</summary>
[TestFixture]
public class KeySharingRulesTests
{
    private static readonly string[] KeyNames = { "E", "G", "F9", "LeftShift", "LeftControl", "LeftAlt", "Mouse3" };

    private static KeyOwner Ours(string text, string context = null, string mod = "Mine", bool blocksUse = false)
    {
        return new KeyOwner($"{mod}/Keys/{text}", mod, text, true, null, context) { BlocksUse = blocksUse };
    }

    private static KeyOwner Other(string text, string context = null)
    {
        return new KeyOwner($"Other/Keys/{text}", "Other", text, false, null, context);
    }

    private static KeyOwner Game(string text, string button, string context = null)
    {
        return new KeyOwner($"Valheim/{button}", "Valheim", text, false, null, context) { Button = button };
    }

    [TestCase(null, null, true, TestName = "a key for everywhere takes the game's key")]
    [TestCase("playing", null, true, TestName = "a key while playing takes the game's key")]
    [TestCase("riding", null, false, TestName = "a key for one situation shares it on purpose")]
    [TestCase(null, "menus", false, TestName = "a control that only acts in a menu is not taken")]
    public void TakesGameKey(string ours, string game, bool expected)
    {
        KeyOwner mine = Ours("R", ours);
        KeyOwner hide = Game("R", "Hide", game);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(KeySharingRules.TakesGameKey(mine, hide), Is.EqualTo(expected));
            Assert.That(KeySharingRules.TakesGameKey(hide, mine), Is.EqualTo(expected));
            Assert.That(KeyConflictRules.Find(new[] { mine, hide }), Has.Count.EqualTo(expected ? 1 : 0));
        }
    }

    [Test]
    public void TwoControlsOfTheGame_OrAnotherModOnOne_AreNoConflictOfOurs()
    {
        KeyOwner run = Game("LeftShift", "Run");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(KeySharingRules.TakesGameKey(run, Game("LeftShift", "AltPlace")), Is.False);
            Assert.That(KeySharingRules.TakesGameKey(Ours("E"), Other("E")), Is.False);
            Assert.That(KeyConflictRules.Find(new[] { run, Game("LeftShift", "AltPlace"), Other("LeftShift") }),
                Is.Empty);
        }
    }

    [TestCase("Shift+E", "E", true)]
    [TestCase("E", "Shift+E", true)]
    [TestCase("Ctrl+Shift+E", "Shift+E", true)]
    [TestCase("Ctrl+E", "Shift+E", false)]
    [TestCase("Shift+E", "F", false)]
    [TestCase("Shift+E", "Shift", false)]
    [TestCase("E", "E", false, Description = "a real conflict, not a note")]
    [TestCase(null, null, false)]
    public void MayReact_TheSameKeyWithMoreOrFewerHeldKeys(string mine, string other, bool expected)
    {
        Assert.That(KeySharingRules.MayReact(Ours(mine), Other(other)), Is.EqualTo(expected));
    }

    [Test]
    public void MayReact_NotWhatCannotHappenTogether()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E"), Ours("E")), Is.False, "the same mod");
            Assert.That(KeySharingRules.MayReact(Other("Shift+E"), Game("E", "Use")), Is.False, "not our key");
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E", "pump"), Ours("E", "kiln", "Two")), Is.False);
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E", "pump"), Ours("E", "pump", "Two")), Is.True);
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E", "pump"), Ours("E", null, "Two")), Is.True);
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E"), Ours("E", "kiln", "Two")), Is.True);
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E", "pump"), Other("E", "other:Other")), Is.True);
        }
    }

    [Test]
    public void MayReact_TheGamesControls()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KeySharingRules.MayReact(Ours("R", "musket"), Game("R", "Hide")), Is.True, "shared on purpose");
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E"), Game("E", "Use")), Is.True);
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E", null, "Mine", true), Game("E", "Use")), Is.False);
            Assert.That(KeySharingRules.MayReact(Ours("Shift+R", null, "Mine", true), Game("R", "Hide")), Is.True);
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E", "boat"), Game("E", "TabRight", "menus")), Is.False);
            Assert.That(KeySharingRules.MayReact(Ours("Shift+E"), Game("E", "TabRight", "menus")), Is.True);
        }
    }

    [Test]
    public void Of_SplitsConflictsFromNotes_AndLeavesTheSettingItselfOut()
    {
        KeyOwner mine = Ours("Shift+E");
        KeyOwner[] owners = { mine, Other("Shift+E"), Other("E"), Other("F") };
        KeySharing sharing = KeySharingRules.Of(mine, owners);
        KeySharing free = KeySharingRules.Of(mine, new[] { mine, Other("F") });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sharing.Same, Is.EqualTo(new[] { owners[1] }));
            Assert.That(sharing.MayReact, Is.EqualTo(new[] { owners[2] }));
            Assert.That(free.Same, Is.Empty);
            Assert.That(free.MayReact, Is.Empty);
        }
    }

    [Test]
    public void NotTold_AKnownConflictStaysQuiet_InAnyOrderOfItsSettings()
    {
        var known = new KeyConflict("F6", new[] { Ours("F6"), Other("F6") });
        var turned = new KeyConflict("F6", new[] { Other("F6"), Ours("F6") });
        var fresh = new KeyConflict("F7", new[] { Ours("F7"), Other("F7") });
        var told = new HashSet<string> { KeySharingRules.Signature(known) };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(KeySharingRules.Signature(known), Is.EqualTo("F6|Mine/Keys/F6|Other/Keys/F6"));
            Assert.That(KeySharingRules.NotTold(new[] { turned, fresh }, told), Is.EqualTo(new[] { fresh }));
        }
    }

    [TestCase(0f, 30)]
    [TestCase(0.5f, 30)]
    [TestCase(1f, 29)]
    [TestCase(29.5f, 1)]
    [TestCase(30f, 0)]
    [TestCase(99f, 0)]
    public void SecondsLeft_CountsDownFromThirty(float solvedFor, int expected)
    {
        Assert.That(KeySharingRules.SecondsLeft(solvedFor), Is.EqualTo(expected));
    }

    [TestCase("Hotkey", "G", "G")]
    [TestCase("Open Key", "leftshift + g", "Shift+G")]
    [TestCase("Shortcut", "Ctrl+Alt+E", "Alt+Ctrl+E")]
    [TestCase("Bind", "shift+Mouse3", "Shift+Mouse3")]
    [TestCase("Hotkey", "None", null)]
    [TestCase("Hotkey", "", null)]
    [TestCase("Hotkey", null, null)]
    [TestCase("Hotkey", "G+", null)]
    [TestCase("Key Material", "Iron", null)]
    [TestCase("Grade", "E", null)]
    [TestCase(null, "E", null)]
    public void KeyText_IsReadOnlyFromASettingNamedLikeAKey(string name, string value, string expected)
    {
        Assert.That(KeyTextRules.Read(name, value, KeyNames), Is.EqualTo(expected));
    }

    [Test]
    public void GameKeys_AreListedOnce_AndKnowWhereTheyAct()
    {
        GameKey[] all = GameKeyRules.All;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(all.Select(k => k.Button), Is.Unique);
            Assert.That(all.Select(k => k.Label), Is.Unique);
            Assert.That(all.Select(k => k.Button + k.Label), Has.None.Empty);
            Assert.That(all.Single(k => k.Button == "Hide").Label, Is.EqualTo("Put weapon away"));
            Assert.That(all.Single(k => k.Button == "Inventory").Situation, Is.Null);
            Assert.That(all.Where(k => k.Situation == "menus").Select(k => k.Button), Is.EqualTo(new[]
            {
                "MapZoomIn", "MapZoomOut", "TabLeft", "TabRight", "ScrollChatUp", "ScrollChatDown"
            }));
            Assert.That(all.Where(k => k.Situation == "building").Select(k => k.Button),
                Is.EqualTo(new[] { "BuildMenu", "Remove", "AltPlace" }));
        }
    }

    [TestCase("<Keyboard>/leftShift", "LeftShift")]
    [TestCase("<Keyboard>/LeftCtrl", "LeftControl")]
    [TestCase("<Keyboard>/3", "Alpha3")]
    [TestCase("<Keyboard>/numpad3", "Keypad3")]
    [TestCase("<Keyboard>/Numpad3", "Keypad3")]
    [TestCase("<Mouse>/middleButton", "Mouse2")]
    [TestCase("<Gamepad>/leftShift", null)]
    [TestCase("<Keyboard>/None", null)]
    [TestCase("leftShift", null)]
    [TestCase("<Keyboard>/a/b", null)]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void KeyOf_TheKeyAControlIsSetTo(string setting, string expected)
    {
        string[] keys = { "LeftShift", "LeftControl", "Alpha3", "Keypad3", "Mouse2", "B" };

        Assert.That(GameKeyRules.KeyOf(setting, keys), Is.EqualTo(expected));
    }

    [TestCase("leftButton", "Mouse0")]
    [TestCase("rightButton", "Mouse1")]
    [TestCase("backButton", "Mouse3")]
    [TestCase("forwardButton", "Mouse4")]
    [TestCase("rightCtrl", "RightControl")]
    [TestCase("enter", "Return")]
    [TestCase("numpadEnter", "KeypadEnter")]
    [TestCase("printScreen", "Print")]
    [TestCase("contextMenu", "Menu")]
    public void KeyOf_ButtonsWithAnotherName(string button, string expected)
    {
        Assert.That(GameKeyRules.KeyOf("<Keyboard>/" + button, new[] { "X", expected }), Is.EqualTo(expected));
    }
}
