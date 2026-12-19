// KyKeyRulesTests.cs - KydlCore 1.3.0: the shared key helper (KyKey) - label, when a press may act, same shortcut.

using System;
using System.Collections.Generic;
using System.Reflection;

namespace KydlCore.Tests.Unit;

/// <summary>
///     KydlCore 1.3.0: the game-free decisions of KyKey - how a shortcut is written (left / right Shift read the same),
///     no press without a player and input, and which two settings are the same shortcut. Reached in the built DLL
///     (Stryker), like PadComboRulesTests.
/// </summary>
[TestFixture]
public class KyKeyRulesTests
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly Type Rules = ModAssembly.Type("KydlCore.Features.Hub.Domain.KyKeyRules");

    private static string Label(string main, params string[] held)
    {
        return (string)Rules.GetMethod("Label", Any).Invoke(null, new object[] { main, held });
    }

    private static string Key(string main, params string[] held)
    {
        return (string)Rules.GetMethod("Key", Any).Invoke(null, new object[] { main, held });
    }

    private static bool MayAct(bool player, bool input)
    {
        return (bool)Rules.GetMethod("MayAct", Any).Invoke(null, new object[] { player, input });
    }

    private static bool NextPending(bool pending, bool active, bool down)
    {
        return (bool)Rules.GetMethod("NextPending", Any).Invoke(null, new object[] { pending, active, down });
    }

    private static List<string> Clashes(params string[] ownerAndKey)
    {
        var pairs = new List<KeyValuePair<string, string>>();
        for (int i = 0; i < ownerAndKey.Length; i += 2)
        {
            pairs.Add(new KeyValuePair<string, string>(ownerAndKey[i], ownerAndKey[i + 1]));
        }

        return (List<string>)Rules.GetMethod("Clashes", Any).Invoke(null, new object[] { pairs.ToArray() });
    }

    [Test]
    public void Label_PutsTheHeldKeysFirst()
    {
        Assert.That(Label("E", "LeftShift"), Is.EqualTo("Shift+E"));
        Assert.That(Label("G", "LeftControl", "RightAlt"), Is.EqualTo("Ctrl+Alt+G"));
    }

    [Test]
    public void Label_LeftAndRightModifiersReadTheSame()
    {
        Assert.That(Label("E", "RightShift"), Is.EqualTo(Label("E", "LeftShift")));
    }

    [Test]
    public void Label_IsEmptyWithoutAKey()
    {
        Assert.That(Label("None", "LeftShift"), Is.Empty);
        Assert.That(Label(null), Is.Empty);
        Assert.That(Label(""), Is.Empty);
    }

    [Test]
    public void Label_KeepsANonModifierKeyAsItIs()
    {
        Assert.That(Label("LeftBracket"), Is.EqualTo("LeftBracket"));
    }

    [TestCase(true, true, true)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    [TestCase(false, false, false)]
    public void MayAct_NeedsAPlayerAndInput(bool player, bool input, bool expected)
    {
        Assert.That(MayAct(player, input), Is.EqualTo(expected));
    }

    [Test]
    public void Key_IgnoresTheOrderAndSideOfTheModifiers()
    {
        Assert.That(Key("E", "RightShift", "LeftControl"), Is.EqualTo(Key("E", "LeftControl", "LeftShift")));
    }

    [Test]
    public void Key_WritesTheSortedModifiersThenTheMainKey()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Key("E", "RightShift", "LeftControl"), Is.EqualTo("Ctrl+Shift+E"));
            Assert.That(Key("F", "LeftShift", "LeftAlt"), Is.EqualTo("Alt+Shift+F"));
            Assert.That(Key("E"), Is.EqualTo("E"));
            Assert.That(Key("E", (string[])null), Is.EqualTo("E"));
        }
    }

    [Test]
    public void Key_IsNullWithoutAKey()
    {
        Assert.That(Key("None"), Is.Null);
        Assert.That(Key(null), Is.Null);
    }

    private static bool Supersedes(string mainA, string[] heldA, string mainB, string[] heldB)
    {
        return (bool)Rules.GetMethod("Supersedes", Any).Invoke(null, new object[] { mainA, heldA, mainB, heldB });
    }

    [Test]
    public void Supersedes_AltPoverP_ButNotTheOtherWay()
    {
        Assert.That(Supersedes("P", new[] { "LeftAlt" }, "P", new string[0]), Is.True);
        Assert.That(Supersedes("P", new string[0], "P", new[] { "LeftAlt" }), Is.False);
    }

    [Test]
    public void Supersedes_SameKeysDifferentKeyOrNoKey_IsFalse()
    {
        Assert.That(Supersedes("P", new[] { "LeftAlt" }, "P", new[] { "RightAlt" }), Is.False);
        Assert.That(Supersedes("P", new[] { "LeftAlt" }, "O", new string[0]), Is.False);
        Assert.That(Supersedes("None", new[] { "LeftAlt" }, "None", new string[0]), Is.False);
        Assert.That(Supersedes("P", new[] { "LeftAlt" }, "P", new[] { "LeftShift" }), Is.False);
    }

    [Test]
    public void Clashes_NamesBothOwnersOfTheSameShortcut()
    {
        List<string> lines = Clashes("A/Controls/Open", Key("E", "LeftShift"), "B/Controls/Grab",
            Key("E", "RightShift"));
        Assert.That(lines, Has.Count.EqualTo(1));
        Assert.That(lines[0], Does.Contain("A/Controls/Open").And.Contain("B/Controls/Grab"));
    }

    [Test]
    public void Clashes_IgnoresNoKeyAndDifferentShortcuts()
    {
        Assert.That(Clashes("A", null, "B", null, "C", Key("E"), "D", Key("E", "LeftShift")), Is.Empty);
    }

    [Test]
    public void Clashes_ThreeOwnersGiveTwoLines()
    {
        Assert.That(Clashes("A", Key("F"), "B", Key("F"), "C", Key("F")), Has.Count.EqualTo(2));
    }

    [TestCase(false, true, true, true)]
    [TestCase(false, true, false, false)]
    [TestCase(true, true, false, true)]
    [TestCase(true, true, true, true)]
    [TestCase(true, false, false, false)]
    [TestCase(false, false, true, false)]
    [TestCase(true, false, true, false)]
    public void NextPending_KeepsAPressOnlyWhileActive(bool pending, bool active, bool down, bool expected)
    {
        Assert.That(NextPending(pending, active, down), Is.EqualTo(expected));
    }
}
