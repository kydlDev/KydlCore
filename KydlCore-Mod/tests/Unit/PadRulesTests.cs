// PadRulesTests.cs - D-176: the KY hub's gamepad navigation decisions - the next control in a direction (aligned
// controls first), t

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace KydlCore.Tests.Unit;

/// <summary>
///     D-176: the KY hub's gamepad navigation decisions - the next control in a direction (aligned controls first), the
///     first control, tab / mod stepping with wrap-around, the open-combo setting and the held-direction repeat.
///     Reached in the built DLL (Stryker), like PageRulesTests.
/// </summary>
[TestFixture]
public class PadRulesTests
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly Type Rules = ModAssembly.Type("KydlCore.Features.Hub.Domain.PadRules");
    private static readonly Type Box = ModAssembly.Type("KydlCore.Features.Hub.Domain.PadBox");
    private static readonly Type Dir = ModAssembly.Type("KydlCore.Features.Hub.Domain.PadDir");

    private static IList Boxes(params float[] xywh)
    {
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Box));
        for (int i = 0; i + 3 < xywh.Length; i += 4)
        {
            list.Add(Activator.CreateInstance(Box, Any | BindingFlags.Instance, null,
                new object[] { xywh[i], xywh[i + 1], xywh[i + 2], xywh[i + 3] }, null));
        }

        return list;
    }

    private static int Next(IList boxes, int current, string dir)
    {
        return (int)Rules.GetMethod("Next", Any).Invoke(null, new[] { boxes, current, Enum.Parse(Dir, dir) });
    }

    private static int First(IList boxes)
    {
        return (int)Rules.GetMethod("First", Any).Invoke(null, new object[] { boxes });
    }

    private static string Step(string[] items, string current, int step)
    {
        return (string)Rules.GetMethod("Step", Any).Invoke(null, new object[] { items, current, step });
    }

    private static bool Repeat(float before, float now)
    {
        return (bool)Rules.GetMethod("RepeatFires", Any).Invoke(null, new object[] { before, now, 0.35f, 0.12f });
    }

    private static (bool ok, string held, string press) Combo(string text)
    {
        object[] args = new object[] { text, null, null };
        bool ok = (bool)Rules.GetMethod("TryParseCombo", Any).Invoke(null, args);
        return (ok, string.Join("+", (string[])args[1]), (string)args[2]);
    }

    // a settings page: label column (not focusable), controls at x 200: rows at y 0, 40, 80; a wide button row at y 120
    private static readonly float[] Page =
        { 200, 0, 300, 30, 200, 40, 300, 30, 200, 80, 300, 30, 0, 120, 120, 30, 130, 120, 120, 30 };

    [Test]
    public void Down_GoesToTheRowBelow()
    {
        Assert.That(Next(Boxes(Page), 0, "Down"), Is.EqualTo(1));
    }

    [Test]
    public void Up_GoesToTheRowAbove()
    {
        Assert.That(Next(Boxes(Page), 2, "Up"), Is.EqualTo(1));
    }

    [Test]
    public void Down_AtTheBottom_Stays()
    {
        Assert.That(Next(Boxes(Page), 4, "Down"), Is.EqualTo(4));
    }

    [Test]
    public void Up_AtTheTop_Stays()
    {
        Assert.That(Next(Boxes(Page), 0, "Up"), Is.EqualTo(0));
    }

    [Test]
    public void Right_InAButtonRow_GoesToTheNextButton()
    {
        Assert.That(Next(Boxes(Page), 3, "Right"), Is.EqualTo(4));
    }

    [Test]
    public void Left_InAButtonRow_GoesToThePreviousButton()
    {
        Assert.That(Next(Boxes(Page), 4, "Left"), Is.EqualTo(3));
    }

    [Test]
    public void Right_WithNothingThere_Stays()
    {
        Assert.That(Next(Boxes(Page), 1, "Right"), Is.EqualTo(1));
    }

    [Test]
    public void Down_FromTheLastRow_PicksTheOverlappingButton()
    {
        Assert.That(Next(Boxes(Page), 2, "Down"), Is.EqualTo(4));
    }

    [Test]
    public void Down_PrefersTheAlignedControl_OverANearerOneToTheSide()
    {
        // current at x 0; candidate A straight below but 100 down; candidate B only 60 down but 300 to the side
        Assert.That(Next(Boxes(0, 0, 100, 30, 0, 100, 100, 30, 300, 60, 100, 30), 0, "Down"), Is.EqualTo(1));
    }

    [Test]
    public void Next_InvalidCurrent_StartsAtTheFirst()
    {
        Assert.That(Next(Boxes(Page), -1, "Down"), Is.EqualTo(0));
        Assert.That(Next(Boxes(Page), 99, "Up"), Is.EqualTo(0));
    }

    [Test]
    public void Next_NoControls_IsMinusOne()
    {
        Assert.That(Next(Boxes(), 0, "Down"), Is.EqualTo(-1));
        Assert.That((int)Rules.GetMethod("Next", Any).Invoke(null, new[] { null, 0, Enum.Parse(Dir, "Down") }),
            Is.EqualTo(-1));
    }

    [Test]
    public void SameRow_IsNotDownward()
    {
        Assert.That(Next(Boxes(0, 0, 50, 30, 100, 0, 50, 30), 0, "Down"), Is.EqualTo(0));
    }

    [Test]
    public void First_IsTopThenLeft()
    {
        Assert.That(First(Boxes(300, 10, 50, 30, 200, 10, 50, 30, 0, 50, 50, 30)), Is.EqualTo(1));
    }

    [Test]
    public void First_TopBeatsLeft()
    {
        Assert.That(First(Boxes(0, 50, 50, 30, 400, 0, 50, 30)), Is.EqualTo(1));
    }

    [Test]
    public void First_OfNothing_IsMinusOne()
    {
        Assert.That(First(Boxes()), Is.EqualTo(-1));
    }

    [Test]
    public void Step_Forward()
    {
        Assert.That(Step(new[] { "a", "b", "c" }, "a", 1), Is.EqualTo("b"));
    }

    [Test]
    public void Step_WrapsForward()
    {
        Assert.That(Step(new[] { "a", "b", "c" }, "c", 1), Is.EqualTo("a"));
    }

    [Test]
    public void Step_WrapsBackward()
    {
        Assert.That(Step(new[] { "a", "b", "c" }, "a", -1), Is.EqualTo("c"));
    }

    [Test]
    public void Step_UnknownCurrent_IsTheFirst()
    {
        Assert.That(Step(new[] { "a", "b" }, "x", 1), Is.EqualTo("a"));
    }

    [Test]
    public void Step_Empty_IsNull()
    {
        Assert.That(Step(new string[0], "a", 1), Is.Null);
        Assert.That(Step(null, "a", 1), Is.Null);
    }

    [Test]
    public void Step_IsCaseSensitive()
    {
        Assert.That(Step(new[] { "a", "A" }, "A", 1), Is.EqualTo("a"));
    }

    [Test]
    public void Combo_Default()
    {
        (bool ok, string held, string press) c = Combo("JoyLTrigger+JoyLBumper+JoyBack");
        Assert.That(c.ok, Is.True);
        Assert.That(c.held, Is.EqualTo("JoyLTrigger+JoyLBumper"));
        Assert.That(c.press, Is.EqualTo("JoyBack"));
    }

    [Test]
    public void Combo_SpacesAreIgnored()
    {
        (bool ok, string held, string press) c = Combo(" JoyLStick + JoyRStick ");
        Assert.That(c.ok, Is.True);
        Assert.That(c.held, Is.EqualTo("JoyLStick"));
        Assert.That(c.press, Is.EqualTo("JoyRStick"));
    }

    [Test]
    public void Combo_OneButton_IsNotACombo_DefaultUsed()
    {
        (bool ok, string held, string press) c = Combo("JoyBack");
        Assert.That(c.ok, Is.False);
        Assert.That(c.press, Is.EqualTo("JoyBack"));
        Assert.That(c.held, Is.EqualTo("JoyLTrigger+JoyLBumper"));
    }

    [Test]
    public void Combo_Empty_DefaultUsed()
    {
        (bool ok, string held, string press) c = Combo(null);
        Assert.That(c.ok, Is.False);
        Assert.That(c.held + "+" + c.press, Is.EqualTo("JoyLTrigger+JoyLBumper+JoyBack"));
    }

    [Test]
    public void Combo_EmptyParts_AreSkipped()
    {
        (bool ok, string held, string press) c = Combo("JoyA++JoyB");
        Assert.That(c.ok, Is.True);
        Assert.That(c.held, Is.EqualTo("JoyA"));
    }

    [Test]
    public void Repeat_FirstPress_Fires()
    {
        Assert.That(Repeat(0f, 0.016f), Is.True);
    }

    [Test]
    public void Repeat_NotHeld_DoesNotFire()
    {
        Assert.That(Repeat(0.5f, 0f), Is.False);
    }

    [Test]
    public void Repeat_BeforeTheDelay_DoesNotFire()
    {
        Assert.That(Repeat(0.2f, 0.3f), Is.False);
    }

    [Test]
    public void Repeat_CrossingTheDelay_Fires()
    {
        Assert.That(Repeat(0.34f, 0.36f), Is.True);
    }

    [Test]
    public void Repeat_InsideAnInterval_DoesNotFire()
    {
        Assert.That(Repeat(0.36f, 0.40f), Is.False);
    }

    [Test]
    public void Repeat_CrossingTheNextInterval_Fires()
    {
        Assert.That(Repeat(0.46f, 0.48f), Is.True);
    }
}
