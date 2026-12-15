// KyConfigTextRulesTests.cs - KyClock in the built mod DLL (reached by reflection, like the other public classes of
// Common)

using System;
using System.Reflection;
using KydlCore.Core;

namespace KydlCore.Tests.Unit;

public class KyConfigTextRulesTests
{
    [TestCase("Enable Mod", "enable_mod")]
    [TestCase("  Hub-Key!! ", "hub_key")]
    [TestCase("A", "a")]
    [TestCase("a1__b2", "a1_b2")]
    [TestCase("***", "")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Slug_IsLowerCaseWithSingleUnderscores(string text, string expected)
    {
        Assert.That(KyConfigTextRules.Slug(text), Is.EqualTo(expected));
    }

    [Test]
    public void Keys_AreBuiltFromModSectionAndSetting()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyConfigTextRules.SectionKey("mymod", "General"), Is.EqualTo("cfg_mymod_general"));
            Assert.That(KyConfigTextRules.NameKey("mymod", "General", "Enable Mod"),
                Is.EqualTo("cfg_mymod_general__enable_mod"));
            Assert.That(KyConfigTextRules.DescriptionKey("mymod", "General", "Enable Mod"),
                Is.EqualTo("cfg_mymod_general__enable_mod_desc"));
            Assert.That(KyConfigTextRules.ValueKey("mymod", "General", "Hub Mode", "Very Fast"),
                Is.EqualTo("cfg_mymod_general__hub_mode_v_very_fast"));
        }
    }

    [Test]
    public void TabKey_IsBuiltFromModAndTitle_AndDiffersFromSectionKeys()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyConfigTextRules.TabKey("mymod", "KY-Items"), Is.EqualTo("cfg_tab_mymod_ky_items"));
            Assert.That(KyConfigTextRules.TabKey("mymod", "Settings"),
                Is.Not.EqualTo(KyConfigTextRules.SectionKey("mymod", "Settings")));
            Assert.That(KyConfigTextRules.TabKey("a", "b"), Is.Not.EqualTo(KyConfigTextRules.TabKey("a", "c")));
            Assert.That(KyConfigTextRules.TabKey("a", "b"), Is.Not.EqualTo(KyConfigTextRules.TabKey("c", "b")));
        }
    }

    [Test]
    public void Keys_OfDifferentSettingsNeverCollide()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyConfigTextRules.NameKey("m", "A", "b"),
                Is.Not.EqualTo(KyConfigTextRules.NameKey("m", "A", "c")));
            Assert.That(KyConfigTextRules.NameKey("m", "A", "b"),
                Is.Not.EqualTo(KyConfigTextRules.NameKey("m", "B", "b")));
            Assert.That(KyConfigTextRules.NameKey("m", "A", "b"),
                Is.Not.EqualTo(KyConfigTextRules.DescriptionKey("m", "A", "b")));
        }
    }
}

/// <summary>KyClock in the built mod DLL (reached by reflection, like the other public classes of Common).</summary>
[TestFixture]
public class KyClockTests
{
    [TearDown]
    public void BackToTheSystemClock()
    {
        Call("Reset");
    }

    private static readonly Type ClockType = ModAssembly.Type("KydlCore.Common.KyClock");
    private static readonly DateTimeOffset Start = new(2026, 12, 14, 8, 30, 0, TimeSpan.Zero);

    private static void Call(string name, params object[] args)
    {
        ClockType.GetMethod(name, BindingFlags.Public | BindingFlags.Static)!.Invoke(null, args);
    }

    private static DateTimeOffset UtcNow()
    {
        return (DateTimeOffset)ClockType.GetProperty("UtcNow", BindingFlags.Public | BindingFlags.Static)!
            .GetValue(null)!;
    }

    private static DateTimeOffset Now()
    {
        return (DateTimeOffset)ClockType.GetProperty("Now", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
    }

    [Test]
    public void Set_StopsTheClockAtThatUtcTime()
    {
        Call("Set", Start);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(UtcNow(), Is.EqualTo(Start));
            Assert.That(UtcNow().Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(Now().UtcDateTime, Is.EqualTo(Start.UtcDateTime));
        }
    }

    [Test]
    public void Set_ConvertsAnOffsetTimeToUtc()
    {
        Call("Set", new DateTimeOffset(2026, 12, 14, 10, 30, 0, TimeSpan.FromHours(2)));
        Assert.That(UtcNow(), Is.EqualTo(Start));
    }

    [Test]
    public void Advance_MovesTheClockOn()
    {
        Call("Set", Start);
        Call("Advance", TimeSpan.FromMinutes(90));
        Assert.That(UtcNow(), Is.EqualTo(Start.AddMinutes(90)));
    }

    [Test]
    public void Reset_ReturnsToTheRunningSystemClock()
    {
        Call("Set", Start);
        Call("Reset");
        DateTimeOffset first = UtcNow();
        DateTimeOffset second = UtcNow();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.GreaterThan(Start), "the system clock is later than the date the test was written");
            Assert.That(second, Is.GreaterThanOrEqualTo(first));
        }
    }
}
