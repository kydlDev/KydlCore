// KyMovedSettingRulesTests.cs - Which old value of a moved setting is used.

using System.Collections.Generic;
using System.Globalization;
using FsCheck;
using KydlCore.Core;

namespace KydlCore.Tests.Unit;

/// <summary>Which old value of a moved setting is used.</summary>
[TestFixture]
public class KyMovedSettingRulesTests
{
    private static readonly Dictionary<string, string> File = new()
    {
        ["General/EnableAll"] = " false ",
        ["General/Enable mod"] = "maybe",
        ["Sound/Volume"] = "0.5"
    };

    private static string TextOf(string section, string key)
    {
        return File.TryGetValue($"{section}/{key}", out string text) ? text : null;
    }

    private static string First(params string[] places)
    {
        return KyMovedSettingRules.First(places, TextOf, t => t != "maybe");
    }

    [Test]
    public void First_TheFirstPlaceThatIsThere_WithoutSpaces()
    {
        Assert.Multiple(() =>
        {
            Assert.That(First("General", "EnableAll", "Sound", "Volume"), Is.EqualTo("false"));
            Assert.That(First("Sound", "Volume", "General", "EnableAll"), Is.EqualTo("0.5"));
        });
    }

    [Test]
    public void First_ATextThatCannotBeRead_IsPassedOver()
    {
        Assert.That(First("General", "Enable mod", "General", "EnableAll"), Is.EqualTo("false"));
    }

    [Test]
    public void First_NothingThere_IsNull()
    {
        Assert.Multiple(() =>
        {
            Assert.That(First("General", "Other"), Is.Null);
            Assert.That(First(), Is.Null);
            Assert.That(First("General", "Other", "Sound"), Is.Null, "a section without a key");
        });
    }

    [TestCase("1", true)]
    [TestCase("0", true)]
    [TestCase("100", true)]
    [TestCase("-0.1", false)]
    [TestCase("100.1", false)]
    [TestCase("much", false)]
    [TestCase("", false)]
    public void IsNumberIn_BothLimitsIncluded(string text, bool expected)
    {
        Assert.That(KyMovedSettingRules.IsNumberIn(text, 0f, 100f), Is.EqualTo(expected));
    }

    [Test]
    public void IsNumberIn_EveryNumberIsInItsOwnRange()
    {
        Props.Check(Prop.ForAll<int>(v =>
            KyMovedSettingRules.IsNumberIn(v.ToString(CultureInfo.InvariantCulture), v, v)));
    }
}
