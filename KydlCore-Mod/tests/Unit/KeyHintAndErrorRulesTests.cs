// KeyHintAndErrorRulesTests.cs - D-176: the gamepad side of the KyKeyHints panels (which binding a row shows, the
// game's gamepad-hint text) and

using System;
using System.Reflection;

namespace KydlCore.Tests.Unit;

/// <summary>
///     D-176: the gamepad side of the KyKeyHints panels (which binding a row shows, the game's gamepad-hint text) and
///     the error counter's rule (an error is ours by its source OR by our types in its text: a Unity-log exception
///     thrown by our code). Reached in the built DLL (Stryker).
/// </summary>
[TestFixture]
public class KeyHintAndErrorRulesTests
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly Type Hints = ModAssembly.Type("KydlCore.Features.Hub.Domain.KeyHintRules");
    private static readonly Type Errors = ModAssembly.Type("KydlCore.Features.Diagnostics.Domain.ErrorRules");

    private static string Binding(string button, string pad)
    {
        return (string)Hints.GetMethod("PadBinding", Any).Invoke(null, new object[] { button, pad });
    }

    private static string Row(string hint, string glyph)
    {
        return (string)Hints.GetMethod("PadRowText", Any).Invoke(null, new object[] { hint, glyph });
    }

    private static bool Ours(string source, string text, params string[] mods)
    {
        return (bool)Errors.GetMethod("IsOurs", Any).Invoke(null, new object[] { source, text, mods });
    }

    private static bool Names(string text, string mod)
    {
        return (bool)Errors.GetMethod("NamesType", Any).Invoke(null, new object[] { text, mod });
    }

    private static string First(string text, int max)
    {
        return (string)Errors.GetMethod("FirstLine", Any).Invoke(null, new object[] { text, max });
    }

    [Test]
    public void GameButton_GetsJoyPrefix()
    {
        Assert.That(Binding("Attack", ""), Is.EqualTo("JoyAttack"));
    }

    [Test]
    public void GamepadButton_WinsOverButton()
    {
        Assert.That(Binding("SecondaryAttack", "Use"), Is.EqualTo("JoyUse"));
    }

    [Test]
    public void JoyName_IsKept()
    {
        Assert.That(Binding(null, "JoyLTrigger"), Is.EqualTo("JoyLTrigger"));
    }

    [Test]
    public void Names_AreTrimmed()
    {
        Assert.That(Binding(" Block ", "  "), Is.EqualTo("JoyBlock"));
    }

    [Test]
    public void KeyOnlyRow_HasNoBinding()
    {
        Assert.That(Binding(null, null), Is.Null);
        Assert.That(Binding("", " "), Is.Null);
    }

    [Test]
    public void PadRow_UsesTheGamesFormat()
    {
        Assert.That(Row("Reload", "<sprite=1>"), Is.EqualTo("Reload <mspace=0.6em> <sprite=1></mspace>"));
    }

    [Test]
    public void PadRow_NullPartsAreEmpty()
    {
        Assert.That(Row(null, null), Is.EqualTo(" <mspace=0.6em> </mspace>"));
    }

    [Test]
    public void OwnSource_IsOurs()
    {
        Assert.That(Ours("GunPowdered", "boom", "KydlCore", "GunPowdered"), Is.True);
    }

    [Test]
    public void SourceCompare_IgnoresCase()
    {
        Assert.That(Ours("gunpowdered", "boom", "GunPowdered"), Is.True);
    }

    [Test]
    public void UnityLogException_WithOurFrame_IsOurs()
    {
        const string nre =
            "NullReferenceException: Object reference not set\nUIInputHint.UpdateInputHints " +
            "()\nKydlCore.Integrations.Valheim.KeyHintPanels:Update(KeyHints)";
        Assert.That(Ours("Unity Log", nre, "GunPowdered", "KydlCore"), Is.True);
    }

    [Test]
    public void UnityLogException_WithoutOurFrame_IsNotOurs()
    {
        Assert.That(Ours("Unity Log", "NullReferenceException\nZNet.Update ()", "KydlCore"), Is.False);
    }

    [Test]
    public void NoMods_NothingIsOurs()
    {
        Assert.That(Ours("KydlCore", "KydlCore.X"), Is.False);
        Assert.That((bool)Errors.GetMethod("IsOurs", Any).Invoke(null, new object[] { "KydlCore", "x", null }),
            Is.False);
    }

    [Test]
    public void BlankModNames_AreSkipped()
    {
        Assert.That(Ours("", "x", "", " "), Is.False);
    }

    [Test]
    public void Namespace_AtLineStart_IsNamed()
    {
        Assert.That(Names("KydlCore.Ui.UiKit:Create()", "KydlCore"), Is.True);
    }

    [Test]
    public void Namespace_AfterSpace_IsNamed()
    {
        Assert.That(Names("at GunPowdered.Features.Musket.X ()", "GunPowdered"), Is.True);
    }

    [Test]
    public void LongerName_IsNotNamed()
    {
        Assert.That(Names("MyKydlCore.Thing", "KydlCore"), Is.False);
    }

    [Test]
    public void NestedNamespace_IsNotNamed()
    {
        Assert.That(Names("Other.KydlCore.Thing", "KydlCore"), Is.False);
    }

    [Test]
    public void FileName_IsNotNamed()
    {
        Assert.That(Names("loaded KydlCore.dll", "KydlCore"), Is.False);
    }

    [Test]
    public void SecondMention_IsFound()
    {
        Assert.That(Names("KydlCore.dll then KydlCore.Hub()", "KydlCore"), Is.True);
    }

    [Test]
    public void Underscore_StartsAType()
    {
        Assert.That(Names("KydlCore._Hidden", "KydlCore"), Is.True);
    }

    [Test]
    public void EmptyInputs_AreNotNamed()
    {
        Assert.That(Names("", "KydlCore"), Is.False);
        Assert.That(Names("KydlCore.X", ""), Is.False);
        Assert.That(Names(null, null), Is.False);
    }

    [Test]
    public void TokenAtTextEnd_IsNotNamed()
    {
        Assert.That(Names("ends with KydlCore.", "KydlCore"), Is.False);
    }

    [Test]
    public void FirstLine_IsTheFirstLine()
    {
        Assert.That(First("one\r\ntwo", 50), Is.EqualTo("one"));
    }

    [Test]
    public void FirstLine_IsCut()
    {
        Assert.That(First("abcdef", 3), Is.EqualTo("abc..."));
    }

    [Test]
    public void FirstLine_ExactLength_IsNotCut()
    {
        Assert.That(First("abc", 3), Is.EqualTo("abc"));
    }

    [Test]
    public void FirstLine_Null_IsEmpty()
    {
        Assert.That(First(null, 3), Is.EqualTo(""));
    }
}
