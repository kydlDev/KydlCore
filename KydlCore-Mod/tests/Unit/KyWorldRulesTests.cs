// KyWorldRules, KyCreatureRules, KyLocationRules (KydlCore 1.3.0): the pure parts of KyTrade, KyDrops, KyCreatures and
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
            KyCreatureRules.TimeFlags(KySpawnTime.Always, out bool day, out bool night);
            Assert.That((day, night), Is.EqualTo((true, true)));
            KyCreatureRules.TimeFlags(KySpawnTime.Day, out day, out night);
            Assert.That((day, night), Is.EqualTo((true, false)));
            KyCreatureRules.TimeFlags(KySpawnTime.Night, out day, out night);
            Assert.That((day, night), Is.EqualTo((false, true)));
        }
    }

    [Test]
    public void ForestFlags_FollowTheForestSetting()
    {
        using (Assert.EnterMultipleScope())
        {
            KyCreatureRules.ForestFlags(KyForest.Both, out bool inside, out bool outside);
            Assert.That((inside, outside), Is.EqualTo((true, true)));
            KyCreatureRules.ForestFlags(KyForest.Yes, out inside, out outside);
            Assert.That((inside, outside), Is.EqualTo((true, false)));
            KyCreatureRules.ForestFlags(KyForest.No, out inside, out outside);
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
            Assert.That(KyCreatureRules.Names(" Blueberries, ,Raspberry ,"), Is.EqualTo(new[] { "Blueberries", "Raspberry" }));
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
            KyLocationRules.IconFlags(KyMapIcon.Never, out bool always, out bool placed);
            Assert.That((always, placed), Is.EqualTo((false, false)));
            KyLocationRules.IconFlags(KyMapIcon.Always, out always, out placed);
            Assert.That((always, placed), Is.EqualTo((true, false)));
            KyLocationRules.IconFlags(KyMapIcon.Explored, out always, out placed);
            Assert.That((always, placed), Is.EqualTo((false, true)));
        }
    }

    [Test]
    public void RotationFlags_FollowTheRotationSetting()
    {
        using (Assert.EnterMultipleScope())
        {
            KyLocationRules.RotationFlags(KyRotation.Fixed, out bool random, out bool slope);
            Assert.That((random, slope), Is.EqualTo((false, false)));
            KyLocationRules.RotationFlags(KyRotation.Random, out random, out slope);
            Assert.That((random, slope), Is.EqualTo((true, false)));
            KyLocationRules.RotationFlags(KyRotation.Slope, out random, out slope);
            Assert.That((random, slope), Is.EqualTo((false, true)));
        }
    }
}
