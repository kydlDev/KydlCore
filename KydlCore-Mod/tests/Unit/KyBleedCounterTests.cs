// KyBleedCounterTests.cs - A bleeding has exactly its ticks, never one less or one more, whatever the frames do.

using System;
using System.Collections.Generic;
using System.Linq;
using FsCheck;
using KydlCore.Core;
using Random = System.Random;

namespace KydlCore.Tests.Unit;

/// <summary>A bleeding has exactly its ticks, never one less or one more, whatever the frames do.</summary>
[TestFixture]
public class KyBleedCounterTests
{
    // millions of frames are counted here: without debug lines, or every mutation run takes hours
    [SetUp]
    public void DebugOff()
    {
        _debugOn = CoreLog.DebugOn;
        CoreLog.DebugOn = null;
    }

    [TearDown]
    public void DebugBack()
    {
        CoreLog.DebugOn = _debugOn;
    }

    private const int MostFrames = 200000;
    private Func<bool> _debugOn;

    // the ticks a bleeding gives when it runs until nothing is left, and half as long again after that
    private static int TicksOf(int total, float delay, Func<int, float> frame)
    {
        var counter = new KyBleedCounter(total, delay);
        int ticks = 0;
        int after = 0;
        for (int i = 0; i < MostFrames && after < 500; i++)
        {
            ticks += counter.Advance(frame(i)) ? 1 : 0;
            after += counter.IsRunning ? 0 : 1;
        }

        return ticks;
    }

    [Test]
    public void EveryTickCount_AtEveryFrameRate_AndStartDelay_IsExact()
    {
        float[] frames = { 0.02f, 1f / 30f, 1f / 60f, 1f / 144f, 1f / 240f, 0.333f, 0.5f, 1f, 1.7f, 5f };
        IEnumerable<string> wrong = from total in Enumerable.Range(1, 30)
                                    from before in Enumerable.Range(0, 32)
                                    from dt in frames
                                    let ticks = TicksOf(total, KyBleedRules.StartDelay(before), _ => dt)
                                    where ticks != total
                                    select $"{total} ticks, frame {dt} s, start {before}: {ticks}";

        Assert.That(wrong, Is.Empty);
    }

    [Test]
    public void RandomFrames_NeverLoseOrAddATick()
    {
        Prop.ForAll(Arb.From(Gen.Choose(1, 60)), Arb.From(Gen.Choose(0, 100)), Arb.From(Gen.Choose(1, int.MaxValue)),
            (total, before, seed) =>
            {
                var random = new Random(seed);
                return TicksOf(total, KyBleedRules.StartDelay(before),
                    _ => (float)(random.NextDouble() * random.NextDouble() * 2d)) == total;
            }).QuickCheckThrowOnFailure();
    }

    [Test]
    public void Ticks_ComeOncePerSecond_AfterTheStartDelay()
    {
        var counter = new KyBleedCounter(3, 0.5f);
        int[] at = Enumerable.Range(1, 64).Where(_ => counter.Advance(0.125f)).ToArray();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(at, Is.EqualTo(new[] { 12, 20, 28 }), "1.5 s, 2.5 s and 3.5 s");
            Assert.That(counter.Done, Is.EqualTo(3));
            Assert.That(counter.Total, Is.EqualTo(3));
            Assert.That(counter.IsRunning, Is.False);
        }
    }

    [Test]
    public void AfterALongStandstill_TheMissedTicksComeOnePerFrame()
    {
        var counter = new KyBleedCounter(4, 0f);

        Assert.That(new[] { 10f, 0.02f, 0.02f, 0.02f, 0.02f }.Select(counter.Advance),
            Is.EqualTo(new[] { true, true, true, true, false }));
    }

    [Test]
    public void ThirtyCreaturesOfOneSwing_AreSpread_AndTheEffectOutlivesTheLastTick()
    {
        float[] delays = Enumerable.Range(0, 30).Select(KyBleedRules.StartDelay).ToArray();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(delays[0], Is.Zero, "a single hit is not delayed");
            Assert.That(delays[1], Is.EqualTo(0.02f).Within(0.0001f));
            Assert.That(delays.GroupBy(d => d).Max(g => g.Count()), Is.EqualTo(2), "at most two in one step");
            Assert.That(delays.Max(), Is.EqualTo(0.3f).Within(0.0001f));
        }
    }
}
