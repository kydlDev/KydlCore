// KeyRulesEdgeTests.cs - which keys work everywhere, how a key's owner is named, and what a line of the key files means

using System.Collections.Generic;
using KydlCore.Features.Hub.Domain;

namespace KydlCore.Tests.Unit;

/// <summary>
///     The exact limits of the key conflict rules and the key files (per-file limit 85 %, user 2026-12-22).
/// </summary>
[TestFixture]
public class KeyRulesEdgeTests
{
    [TestCase("Insert")]
    [TestCase("Delete")]
    [TestCase("Home")]
    [TestCase("End")]
    [TestCase("PageUp")]
    [TestCase("PageDown")]
    [TestCase("Pause")]
    [TestCase("ScrollLock")]
    [TestCase("Print")]
    [TestCase("Backspace")]
    [TestCase("F1")]
    [TestCase("F15")]
    [TestCase("LeftShift+F6")]
    public void AnUnknownModsKeyThatWorksEverywhere_HasNoSituation(string key)
    {
        Assert.That(KeyConflictRules.ContextForUnknown(key, "Mod"), Is.Null);
    }

    [TestCase("F0")]
    [TestCase("F16")]
    [TestCase("F")]
    [TestCase("X5")]
    [TestCase("5")]
    [TestCase("E")]
    [TestCase(null)]
    public void AnUnknownModsOtherKeys_BelongToThatMod(string key)
    {
        Assert.That(KeyConflictRules.ContextForUnknown(key, "Mod"), Is.EqualTo("other:Mod"));
    }

    [TestCase("guid/Attack", "Rider / Attack")]
    [TestCase("guid/Keys/Attack", "Rider / Attack")]
    [TestCase("guid", "guid")]
    public void Display_NamesTheModAndTheSetting(string id, string expected)
    {
        Assert.That(KeyConflictRules.Display(new KeyOwner(id, "Rider", "E", true, null)), Is.EqualTo(expected));
    }

    [Test]
    public void ObservedClash_AnEmptySituation_IsNone()
    {
        var clash = new ObservedClash("E", "a", "b", "", "");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(clash.ContextA, Is.Null);
            Assert.That(clash.ContextB, Is.Null);
        }
    }

    [Test]
    public void KeyReadLog_NoLineAndAnEmptyLine_AreTheSame()
    {
        var log = new KeyReadLog();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(log.Remember(null), Is.True);
            Assert.That(log.Remember(""), Is.False);
        }
    }

    [TestCase("|a|b")]
    [TestCase("E||b")]
    [TestCase("E|a|")]
    [TestCase("E|a|b|c")]
    [TestCase(null)]
    public void KeyReadLog_ALineWithAMissingPart_IsNotRead(string line)
    {
        Assert.That(KeyReadLog.Parse(line), Is.Null);
    }

    [Test]
    public void KnownKeys_TheBuiltInKey_IsFoundWhateverTheCase()
    {
        List<KnownKey> found = KnownKeys.For("Digi.Valheim.ShiftFillFromStorage", null);

        Assert.That(found, Has.Count.EqualTo(1));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(found[0].ModName, Is.EqualTo("Shift Fill From Storage"));
            Assert.That(found[0].What, Is.EqualTo("Shift + Use on a station"));
            Assert.That(found[0].Text, Is.EqualTo("Shift+E"));
            Assert.That(found[0].Context, Is.EqualTo(KnownKeys.Stations));
        }
    }

    [Test]
    public void KnownKeys_ThePlayersOwnLines_AreFoundToo()
    {
        List<KnownKey> found = KnownKeys.For("my.mod", new[] { new KnownKey("my.mod", "Mine", "Jump", "J", null) });

        Assert.That(found, Has.Count.EqualTo(1));
        Assert.That(found[0].Text, Is.EqualTo("J"));
    }

    [TestCase("g|Mod|Jump|J|riding", "riding")]
    [TestCase("g|Mod|Jump|J|", null)]
    [TestCase("g|Mod|Jump|J", null)]
    public void KnownKeys_Parse_TheSituationIsOptional(string line, string expected)
    {
        Assert.That(KnownKeys.Parse(line).Context, Is.EqualTo(expected));
    }
}
