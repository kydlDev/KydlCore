// PadRulesEdgeTests.cs - where the gamepad focus goes when controls lie exactly at a limit, side by side or on both
// sides

using System;
using KydlCore.Features.Hub.Domain;

namespace KydlCore.Tests.Unit;

/// <summary>
///     The exact limits of <see cref="PadRules" /> (per-file limit 85 %, user 2026-12-22). Every box is 10 x 10; the
///     control in focus is always number 0. Each case offers two controls and only the rule under test tells them
///     apart.
/// </summary>
[TestFixture]
public class PadRulesEdgeTests
{
    private const float Size = 10f;

    private static PadBox Box(float x, float y)
    {
        return new PadBox(x, y, Size, Size);
    }

    private static PadDir Way(bool sideways)
    {
        return sideways ? PadDir.Right : PadDir.Down;
    }

    private static PadBox Turned(PadBox box, bool sideways)
    {
        return sideways ? new PadBox(box.Y, box.X, box.H, box.W) : box;
    }

    [TestCase(0f, 10f, 5f, 9f, 0, Description = "exactly 1 px higher is still the same row: the left one")]
    [TestCase(0f, 10f, 5f, 10.5f, 0, Description = "a little lower and to the right")]
    [TestCase(5f, 10f, 0f, 11f, 1, Description = "exactly 1 px lower is the same row: the left one")]
    [TestCase(0f, 10f, 0f, 10f, 0, Description = "same place: the first")]
    [TestCase(0f, 10f, 5f, 8f, 1, Description = "a row higher")]
    public void First_TopRowThenLeft(float x0, float y0, float x1, float y1, int expected)
    {
        Assert.That(PadRules.First(new[] { Box(x0, y0), Box(x1, y1) }), Is.EqualTo(expected));
    }

    [Test]
    public void Next_AnIndexJustPastTheEnd_StartsAtTheFirst()
    {
        Assert.That(PadRules.Next(new[] { Box(5, 50), Box(5, 0) }, 2, PadDir.Down), Is.EqualTo(1));
    }

    [TestCase(nameof(PadDir.Left), 100f, 0f)]
    [TestCase(nameof(PadDir.Right), -100f, 0f)]
    [TestCase(nameof(PadDir.Up), 0f, 100f)]
    [TestCase(nameof(PadDir.Down), 0f, -100f)]
    public void Next_OnlyAControlOnTheOtherSide_StaysWhereItIs(string dir, float x, float y)
    {
        Assert.That(PadRules.Next(new[] { Box(0, 0), Box(x, y) }, 0, (PadDir)Enum.Parse(typeof(PadDir), dir)),
            Is.EqualTo(0));
    }

    [Test]
    public void Next_ExactlyOnePixelAhead_Counts()
    {
        Assert.That(PadRules.Next(new[] { Box(0, 0), Box(0, 1) }, 0, PadDir.Down), Is.EqualTo(1));
    }

    // the same picture is used downwards and, turned by a quarter, to the right
    [TestCase(false)]
    [TestCase(true)]
    public void Next_PartlyBelow_CountsAsStraightAhead(bool sideways)
    {
        // number 1 overlaps by half (30 away), number 2 is straight ahead but 35 away
        PadBox[] boxes = { Box(0, 0), Turned(Box(5, 30), sideways), Turned(Box(0, 35), sideways) };

        Assert.That(PadRules.Next(boxes, 0, Way(sideways)), Is.EqualTo(1));
    }

    [TestCase(false, 10f)]
    [TestCase(false, -10f)]
    [TestCase(true, 10f)]
    [TestCase(true, -10f)]
    public void Next_TouchingOnlyAtTheCorner_IsNotStraightAhead(bool sideways, float beside)
    {
        // number 1 is nearer (20 away) but beside: 20 + 2 x 10 = 40; number 2 straight ahead at 30 wins
        PadBox[] boxes = { Box(0, 0), Turned(Box(beside, 20), sideways), Turned(Box(0, 30), sideways) };

        Assert.That(PadRules.Next(boxes, 0, Way(sideways)), Is.EqualTo(2));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Next_FarToTheSide_CountsTheSidewaysWayDouble(bool sideways)
    {
        // number 1: 20 ahead, 30 beside = 80; number 2: straight ahead at 70
        PadBox[] boxes = { Box(0, 0), Turned(Box(30, 20), sideways), Turned(Box(0, 70), sideways) };

        Assert.That(PadRules.Next(boxes, 0, Way(sideways)), Is.EqualTo(2));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Next_FarFromTheCorner_TheWayIsMeasuredFromTheControl(bool sideways)
    {
        // number 1: 20 ahead, 20 beside = 60; number 2: straight ahead at 70
        PadBox[] boxes =
        {
            Turned(Box(100, 0), sideways), Turned(Box(120, 20), sideways), Turned(Box(100, 70), sideways)
        };

        Assert.That(PadRules.Next(boxes, 0, Way(sideways)), Is.EqualTo(1));
    }

    [Test]
    public void Next_Upwards_PartlyAboveCountsAsStraightAhead()
    {
        PadBox[] boxes = { Box(0, 100), Box(5, 70), Box(0, 65) };

        Assert.That(PadRules.Next(boxes, 0, PadDir.Up), Is.EqualTo(1));
    }

    [TestCase("x", 2, "a", Description = "an unknown value starts at the first, whatever the step")]
    [TestCase("b", 1, "c")]
    [TestCase("c", 1, "a")]
    [TestCase("a", -1, "c")]
    public void Step_WalksRoundTheList(string current, int step, string expected)
    {
        Assert.That(PadRules.Step(new[] { "a", "b", "c" }, current, step), Is.EqualTo(expected));
    }

    [Test]
    public void Step_AValueThatIsInTheListTwice_CountsFromTheFirst()
    {
        Assert.That(PadRules.Step(new[] { "a", "b", "a" }, "a", 1), Is.EqualTo("b"));
    }

    [TestCase(0.25f, 0.5f, 0.5f, 0.25f, true, Description = "exactly at the delay")]
    [TestCase(0.5f, 0.625f, 0.5f, 0.25f, false, Description = "inside the same interval")]
    [TestCase(0.5f, 0.75f, 0.5f, 0.25f, true, Description = "one interval later")]
    [TestCase(0.125f, 0.25f, 0.5f, 0.25f, false, Description = "before the delay")]
    [TestCase(0.9f, 0.7f, 0.5f, -0.25f, false, Description = "no usable interval")]
    [TestCase(0f, 0.1f, 0.5f, 0.25f, true, Description = "the press itself")]
    [TestCase(0f, -1f, 0.5f, 0.25f, false, Description = "not held")]
    public void RepeatFires_AtTheLimits(float before, float now, float delay, float interval, bool expected)
    {
        Assert.That(PadRules.RepeatFires(before, now, delay, interval), Is.EqualTo(expected));
    }
}
