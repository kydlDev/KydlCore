// ConfigTextWidthTests.cs - how wide the text box of a setting is

using System;
using FsCheck;

namespace KydlCore.Tests.Unit;

/// <summary>ConfigControlMap.TextWidth: the box fits the text between a smallest and a largest width.</summary>
[TestFixture]
public class ConfigTextWidthTests
{
    private static readonly Type Map = ModAssembly.Type("KydlCore.Presentation.Hub.Pages.ConfigControlMap");

    private static float Width(string text)
    {
        return (float)Map.GetMethod("TextWidth", ModAssembly.AllMembers).Invoke(null, new object[] { text });
    }

    [TestCase(0, 360f)]
    [TestCase(42, 360f)]
    [TestCase(43, 368f)]
    [TestCase(60, 504f)]
    [TestCase(67, 560f)]
    [TestCase(68, 560f)]
    [TestCase(500, 560f)]
    public void WidthFollowsTheLength(int length, float expected)
    {
        Assert.That(Width(new string('a', length)), Is.EqualTo(expected));
    }

    [Test]
    public void NoTextGetsTheSmallestBox()
    {
        Assert.That(Width(null), Is.EqualTo(360f));
    }

    [Test]
    public void FourIngredientsFit()
    {
        const string recipe = "AskHide:10:5, CharredBone:2:1, Blackwood:5:3, FlametalNew:6:2";
        const float widestAverageCharacter = 7.5f;
        Assert.That(Width(recipe), Is.GreaterThan(recipe.Length * widestAverageCharacter));
    }

    [Test]
    public void ALongerTextNeverGetsASmallerBox()
    {
        Prop.ForAll<PositiveInt, PositiveInt>((a, b) =>
            Width(new string('x', a.Get)) <= Width(new string('x', a.Get + b.Get))).QuickCheckThrowOnFailure();
    }
}
