// KyWorldRulesTests.cs - the ky world rules tests

// KyLocations.

using KydlCore.Core;

namespace KydlCore.Tests.Unit;

public class KyWorldRulesTests
{
    [TestCase("Haldor", KyTrader.Haldor)]
    [TestCase("Hildir(Clone)", KyTrader.Hildir)]
    [TestCase("  BogWitch ", KyTrader.BogWitch)]
    [TestCase("Boar", KyTrader.None)]
    [TestCase("", KyTrader.None)]
    [TestCase(null, KyTrader.None)]
    public void TraderOf_ReadsThePrefabName(string name, KyTrader expected)
    {
        Assert.That(KyWorldRules.TraderOf(name), Is.EqualTo(expected));
    }

    [TestCase(-1f, 0f)]
    [TestCase(0f, 0f)]
    [TestCase(0.25f, 0.25f)]
    [TestCase(1f, 1f)]
    [TestCase(7f, 1f)]
    public void Chance_IsCutToZeroToOne(float chance, float expected)
    {
        Assert.That(KyWorldRules.Chance(chance), Is.EqualTo(expected));
    }

    [TestCase(1, 5, 5)]
    [TestCase(3, 3, 3)]
    [TestCase(4, 2, 4)]
    public void MaxAmount_IsNeverBelowTheMinimum(int min, int max, int expected)
    {
        Assert.That(KyWorldRules.MaxAmount(min, max), Is.EqualTo(expected));
    }

    [Test]
    public void TraderFlags_CanBeCombined()
    {
        KyTrader both = KyTrader.Haldor | KyTrader.Hildir;
        using (Assert.EnterMultipleScope())
        {
            Assert.That((both & KyTrader.Haldor) != 0, Is.True);
            Assert.That((both & KyTrader.BogWitch) != 0, Is.False);
        }
    }
}

public class KyCreatureRulesTests
{
    [Test]
    public void TimeFlags_FollowTheSpawnTime()
    {
        using (Assert.EnterMultipleScope())
        {
            (bool day, bool night) = KyCreatureRules.TimeFlags(KySpawnTime.Always);
            Assert.That((day, night), Is.EqualTo((true, true)));
            (day, night) = KyCreatureRules.TimeFlags(KySpawnTime.Day);
            Assert.That((day, night), Is.EqualTo((true, false)));
            (day, night) = KyCreatureRules.TimeFlags(KySpawnTime.Night);
            Assert.That((day, night), Is.EqualTo((false, true)));
        }
    }

    [Test]
    public void ForestFlags_FollowTheForestSetting()
    {
        using (Assert.EnterMultipleScope())
        {
            (bool inside, bool outside) = KyCreatureRules.ForestFlags(KyForest.Both);
            Assert.That((inside, outside), Is.EqualTo((true, true)));
            (inside, outside) = KyCreatureRules.ForestFlags(KyForest.Yes);
            Assert.That((inside, outside), Is.EqualTo((true, false)));
            (inside, outside) = KyCreatureRules.ForestFlags(KyForest.No);
            Assert.That((inside, outside), Is.EqualTo((false, true)));
        }
    }

    [Test]
    public void MaxLevel_IsThreeWithStarsAndOneWithout()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyCreatureRules.MaxLevel(true), Is.EqualTo(3));
            Assert.That(KyCreatureRules.MaxLevel(false), Is.EqualTo(1));
        }
    }

    [Test]
    public void Names_TrimsAndSkipsEmptyParts()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyCreatureRules.Names(" Blueberries, ,Raspberry ,"),
                Is.EqualTo(new[] { "Blueberries", "Raspberry" }));
            Assert.That(KyCreatureRules.Names(""), Is.Empty);
            Assert.That(KyCreatureRules.Names(null), Is.Empty);
        }
    }
}

public class KyLocationRulesTests
{
    [Test]
    public void IconFlags_FollowTheIconSetting()
    {
        using (Assert.EnterMultipleScope())
        {
            (bool always, bool placed) = KyLocationRules.IconFlags(KyMapIcon.Never);
            Assert.That((always, placed), Is.EqualTo((false, false)));
            (always, placed) = KyLocationRules.IconFlags(KyMapIcon.Always);
            Assert.That((always, placed), Is.EqualTo((true, false)));
            (always, placed) = KyLocationRules.IconFlags(KyMapIcon.Explored);
            Assert.That((always, placed), Is.EqualTo((false, true)));
        }
    }

    [Test]
    public void RotationFlags_FollowTheRotationSetting()
    {
        using (Assert.EnterMultipleScope())
        {
            (bool random, bool slope) = KyLocationRules.RotationFlags(KyRotation.Fixed);
            Assert.That((random, slope), Is.EqualTo((false, false)));
            (random, slope) = KyLocationRules.RotationFlags(KyRotation.Random);
            Assert.That((random, slope), Is.EqualTo((true, false)));
            (random, slope) = KyLocationRules.RotationFlags(KyRotation.Slope);
            Assert.That((random, slope), Is.EqualTo((false, true)));
        }
    }
}
