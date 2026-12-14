// PadComboRulesTests.cs - D-177: the gamepad combo of a mod action (KyPadCombo) - reading the setting ("None" and
// single buttons are no

using System;
using System.Collections.Generic;
using System.Reflection;

namespace KydlCore.Tests.Unit;

/// <summary>
///     D-177: the gamepad combo of a mod action (KyPadCombo) - reading the setting ("None" and single buttons are no
///     combo), the compare key (held order does not matter), clashes between mods, the readable text and the glyph
///     join. Reached in the built DLL (Stryker), like PadRulesTests.
/// </summary>
[TestFixture]
public class PadComboRulesTests
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly Type Rules = ModAssembly.Type("KydlCore.Features.Hub.Domain.PadComboRules");

    private static (bool ok, string held, string press) Parse(string text)
    {
        object[] args = new object[] { text, null, null };
        bool ok = (bool)Rules.GetMethod("TryParse", Any).Invoke(null, args);
        return (ok, string.Join("+", (string[])args[1]), (string)args[2]);
    }

    private static string Key(string text)
    {
        return (string)Rules.GetMethod("Key", Any).Invoke(null, new object[] { text });
    }

    private static string Shown(string text)
    {
        return (string)Rules.GetMethod("Shown", Any).Invoke(null, new object[] { text });
    }

    private static string Join(params string[] glyphs)
    {
        return (string)Rules.GetMethod("JoinGlyphs", Any)
            .Invoke(null, new object[] { glyphs == null ? null : new List<string>(glyphs) });
    }

    private static List<string> Clashes(params string[] ownerCombo)
    {
        var pairs = new List<KeyValuePair<string, string>>();
        for (int i = 0; i + 1 < ownerCombo.Length; i += 2)
        {
            pairs.Add(new KeyValuePair<string, string>(ownerCombo[i], ownerCombo[i + 1]));
        }

        return (List<string>)Rules.GetMethod("Clashes", Any).Invoke(null, new object[] { pairs.ToArray() });
    }

    [Test]
    public void Parse_HoldsAllButTheLast_PressesTheLast()
    {
        Assert.That(Parse("JoyLTrigger+JoyLBumper+JoyDPadUp"),
            Is.EqualTo((true, "JoyLTrigger+JoyLBumper", "JoyDPadUp")));
        Assert.That(Parse(" JoyLTrigger + JoyButtonY "), Is.EqualTo((true, "JoyLTrigger", "JoyButtonY")));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("None")]
    [TestCase("none")]
    [TestCase("JoyButtonY")]
    [TestCase(" + ")]
    public void Parse_NoneEmptyOrOneButton_IsNoCombo(string text)
    {
        Assert.That(Parse(text), Is.EqualTo((false, "", (string)null)));
        Assert.That(Key(text), Is.Null);
        Assert.That(Shown(text), Is.EqualTo("None"));
    }

    [Test]
    public void Key_HeldOrderAndCase_DoNotMatter_ThePressedButtonDoes()
    {
        Assert.That(Key("JoyLTrigger+JoyLBumper+JoyDPadUp"), Is.EqualTo(Key("joylbumper+JoyLTrigger+JoyDPadUp")));
        Assert.That(Key("JoyLTrigger+JoyLBumper+JoyDPadUp"), Is.EqualTo("joylbumper+joyltrigger>joydpadup"));
        Assert.That(Key("JoyLTrigger+JoyLBumper+JoyDPadUp"), Is.Not.EqualTo(Key("JoyLTrigger+JoyDPadUp+JoyLBumper")));
    }

    [Test]
    public void Clashes_SameComboTwice_OneLine_NamesBothOwners()
    {
        List<string> lines = Clashes("Hub", "JoyLTrigger+JoyLBumper+JoyBack", "RearView/Small",
            "JoyLBumper+JoyLTrigger+JoyBack", "Focus/Toggle", "JoyLTrigger+JoyLBumper+JoyDPadUp");
        Assert.That(lines, Is.EqualTo(new[] { "Hub and RearView/Small both use LB + LT + Select / Back" }));
    }

    [Test]
    public void Clashes_ThreeTheSame_TwoLines_AgainstTheFirst()
    {
        List<string> lines = Clashes("A", "JoyLTrigger+JoyButtonY", "B", "JoyLTrigger+JoyButtonY", "C",
            "JoyLTrigger+JoyButtonY");
        Assert.That(lines, Is.EqualTo(new[] { "A and B both use LT + Y", "A and C both use LT + Y" }));
    }

    [Test]
    public void Clashes_NoneNeverClashes_NullListIsEmpty()
    {
        Assert.That(Clashes("A", "None", "B", "None", "C", ""), Is.Empty);
        Assert.That((List<string>)Rules.GetMethod("Clashes", Any).Invoke(null, new object[] { null }), Is.Empty);
    }

    [Test]
    public void Shown_ShortNames_UnknownAsTheyAre()
    {
        Assert.That(Shown("JoyLTrigger+JoyLBumper+JoyDPadRight"), Is.EqualTo("LT + LB + D-pad right"));
        Assert.That(Shown("JoyRBumper+JoyRTrigger+JoyButtonA+JoyButtonB+JoyButtonX"),
            Is.EqualTo("RB + RT + A + B + X"));
        Assert.That(Shown("JoyLStick+JoyRStick"), Is.EqualTo("L3 + R3"));
        Assert.That(Shown("JoyStart+JoyDPadDown+JoyDPadLeft+JoyDPadUp"),
            Is.EqualTo("Start + D-pad down + D-pad left + D-pad up"));
        Assert.That(Shown("JoyAltKeys+JoyFoo"), Is.EqualTo("JoyAltKeys + JoyFoo"));
        Assert.That(Shown("JoyLTrigger+JoyY"), Is.EqualTo("LT + JoyY"));
    }

    [Test]
    public void JoinGlyphs_SkipsEmpty_NullIsEmpty()
    {
        Assert.That(Join("<sprite=1>", "", null, "<sprite=7>"), Is.EqualTo("<sprite=1> + <sprite=7>"));
        Assert.That(Join("<sprite=3>"), Is.EqualTo("<sprite=3>"));
        Assert.That(Join(null), Is.EqualTo(""));
    }
}
