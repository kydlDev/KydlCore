// KyBleedRulesTests.cs - How many ticks a bleeding has, how long it lasts and when a tick is due ...

using KydlCore.Core;

namespace KydlCore.Tests.Unit;

/// <summary>How many ticks a bleeding has, how long it lasts and when a tick is due.</summary>
[TestFixture]
public class KyBleedRulesTests
{
    [TestCase(5f, 5)]
    [TestCase(4.6f, 5)]
    [TestCase(1.4f, 1)]
    [TestCase(1f, 1)]
    [TestCase(0f, 1)]
    [TestCase(-3f, 1)]
    [TestCase(float.NaN, 1)]
    public void Ticks_AreOnePerSecondAndAtLeastOne(float seconds, int expected)
    {
        Assert.That(KyBleedRules.Ticks(seconds), Is.EqualTo(expected));
    }

    [Test]
    public void TheEffectOutlivesItsLastTickByHalfASecond()
    {
        Assert.That(KyBleedRules.Lifetime(5), Is.EqualTo(5.5f));
    }

    [Test]
    public void ATickIsDueOnlyWhenItsSecondIsOver()
    {
        float timer = 1f;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyBleedRules.TickDue(ref timer, 0.75f), Is.False);
            Assert.That(timer, Is.EqualTo(0.25f));
            Assert.That(KyBleedRules.TickDue(ref timer, 0.25f), Is.True, "exactly at the end of the second");
            Assert.That(timer, Is.EqualTo(1f));
        }
    }

    [Test]
    public void ALongFrame_DoesNotShiftTheNextTick()
    {
        float timer = 0.25f;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyBleedRules.TickDue(ref timer, 0.5f), Is.True);
            Assert.That(timer, Is.EqualTo(0.75f));
        }
    }

    [Test]
    public void FiveSecondsOfFrames_GiveFiveTicks()
    {
        float timer = KyBleedRules.TickSeconds;
        int ticks = 0;
        for (int frame = 0; frame < 5 * 64; frame++)
        {
            ticks += KyBleedRules.TickDue(ref timer, 1f / 64f) ? 1 : 0;
        }

        Assert.That(ticks, Is.EqualTo(5));
    }
}
