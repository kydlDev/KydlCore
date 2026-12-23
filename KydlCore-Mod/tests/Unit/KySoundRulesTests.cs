// KySoundRulesTests.cs - Cutting the quiet start of a sound and making it louder.

using System;
using System.Linq;
using FsCheck;
using KydlCore.Core;

namespace KydlCore.Tests.Unit;

/// <summary>Cutting the quiet start of a sound and making it louder.</summary>
[TestFixture]
public class KySoundRulesTests
{
    private const int Frequency = 1000; // 5 ms = 5 frames, 3 ms = 3 frames
    private const float Tolerance = 0.0001f;

    [Test]
    public void Peak_IsTheHighestLevel_AlsoOfANegativeSample()
    {
        Assert.Multiple(() =>
        {
            Assert.That(KySoundRules.Peak(new[] { 0.1f, -0.8f, 0.5f }), Is.EqualTo(0.8f));
            Assert.That(KySoundRules.Peak(new[] { 0.6f, -0.2f }), Is.EqualTo(0.6f));
            Assert.That(KySoundRules.Peak(Array.Empty<float>()), Is.Zero);
        });
    }

    [Test]
    public void IsSilent_OnlyBelowTheLimit()
    {
        Assert.Multiple(() =>
        {
            Assert.That(KySoundRules.IsSilent(0f), Is.True);
            Assert.That(KySoundRules.IsSilent(0.00009f), Is.True);
            Assert.That(KySoundRules.IsSilent(0.0001f), Is.False);
            Assert.That(KySoundRules.IsSilent(1f), Is.False);
        });
    }

    [TestCase(20, 1, 15)]
    [TestCase(20, 2, 5)]
    [TestCase(5, 1, 0)]
    [TestCase(6, 1, 1)]
    [TestCase(2, 1, 0)]
    public void StartFrame_IsFiveMillisecondsBeforeTheFirstLoudSample(int loudSample, int channels, int expected)
    {
        float[] data = new float[40];
        data[loudSample] = -0.05f; // exactly a tenth of the peak, so it counts
        data[30] = 0.5f;
        Assert.That(KySoundRules.StartFrame(data, channels, Frequency, 0.5f), Is.EqualTo(expected));
    }

    [Test]
    public void StartFrame_SamplesBelowATenthOfThePeak_AreLeadIn()
    {
        float[] data = Enumerable.Repeat(0.049f, 40).ToArray();
        data[25] = 0.5f;
        Assert.That(KySoundRules.StartFrame(data, 1, Frequency, 0.5f), Is.EqualTo(20));
    }

    [Test]
    public void StartFrame_NothingReachesTheLevel_StartsAtTheBeginning()
    {
        Assert.That(KySoundRules.StartFrame(new float[10], 1, Frequency, 1f), Is.Zero);
    }

    [Test]
    public void Trim_CutsTheStart_FadesInOverThreeMilliseconds_AndIsAsLoudAsItCan()
    {
        float[] trimmed = KySoundRules.Trim(new[] { 9f, 9f, 0.49f, 0.49f, 0.49f, 0.49f, -0.49f }, 1, Frequency, 2,
            0.49f);
        Assert.That(trimmed, Is.EqualTo(new[] { 0f, 0.98f / 3f, 0.98f * 2f / 3f, 0.98f, -0.98f }).Within(Tolerance));
    }

    [Test]
    public void Trim_BothChannelsOfAFrame_FadeAlike()
    {
        float[] trimmed = KySoundRules.Trim(Enumerable.Repeat(0.98f, 10).ToArray(), 2, Frequency, 1, 0.98f);
        Assert.That(trimmed,
            Is.EqualTo(new[] { 0f, 0f, 0.98f / 3f, 0.98f / 3f, 0.98f * 2f / 3f, 0.98f * 2f / 3f, 0.98f, 0.98f })
                .Within(Tolerance));
    }

    [Test]
    public void Trim_LoudClip_IsNotMadeQuieter_AndStaysInRange()
    {
        float[] trimmed = KySoundRules.Trim(new[] { 0f, 2f, -2f, 1f }, 1, 1, 0, 2f);
        Assert.That(trimmed, Is.EqualTo(new[] { 0f, 1f, -1f, 1f }), "a low sample rate still fades one frame");
    }

    [Test]
    public void Amplify_QuietSamples_AreMultiplied()
    {
        float[] data = { 0.2f, -0.4f, 0f };
        int limited = KySoundRules.Amplify(data, 1.5f);
        Assert.Multiple(() =>
        {
            Assert.That(data, Is.EqualTo(new[] { 0.3f, -0.6f, 0f }).Within(Tolerance));
            Assert.That(limited, Is.Zero);
        });
    }

    [Test]
    public void Amplify_LoudSamples_AreBentTowardsOne()
    {
        float[] data = { 0.7f, 0.5f, -0.5f, 5f };
        int limited = KySoundRules.Amplify(data, 2f);
        float one = 0.7f + 0.3f * (float)Math.Tanh(1d);
        float first = 0.7f + 0.3f * (float)Math.Tanh(0.7d / 0.3d);
        Assert.Multiple(() =>
        {
            Assert.That(data, Is.EqualTo(new[] { first, one, -one, 1f }).Within(Tolerance));
            Assert.That(limited, Is.EqualTo(4));
        });
    }

    [Test]
    public void Amplify_ALevelAtTheKnee_IsNotLimited()
    {
        float[] data = { 0.7f };
        Assert.That(KySoundRules.Amplify(data, 1f), Is.Zero);
    }

    [Test]
    public void Trim_ThenPeak_NeverAboveOne()
    {
        Props.Check(Prop.ForAll<int[]>(raw =>
        {
            float[] data = raw.Select(v => v % 1001 / 1000f).ToArray();
            float peak = KySoundRules.Peak(data);
            return KySoundRules.IsSilent(peak) ||
                   KySoundRules.Peak(KySoundRules.Trim(data, 1, Frequency, 0, peak)) <= 1f;
        }));
    }
}
