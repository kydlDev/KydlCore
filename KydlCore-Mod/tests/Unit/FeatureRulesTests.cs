// FeatureRulesTests.cs - the feature rules tests

using KydlCore.Core;

namespace KydlCore.Tests.Unit;

public class FeatureRulesTests
{
    [TestCase(true, true, true)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    [TestCase(false, false, false)]
    public void IsOn_NeedsBothSwitches(bool enableMod, bool own, bool expected)
    {
        Assert.That(FeatureRules.IsOn(enableMod, own), Is.EqualTo(expected));
    }
}
