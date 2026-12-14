// ReplaceMissingTests.cs - the replace missing tests

using System.Collections.Generic;
using System.Reflection;

namespace KydlCore.Tests.Unit;

/// 1.2.4: "[key]" that the game prints for a missing word of a registered mod table gets the English text back, also
/// inside a longer text (ModContexts.ReplaceMissing, reached in the built DLL).
public class ReplaceMissingTests
{
    private const string ContextsType = "KydlCore.Common.ModContexts";

    [SetUp]
    public void Register()
    {
        ModAssembly.Call(ContextsType, "ResetAllForTests");
        object ctx = ModAssembly.Call(ContextsType, "For", typeof(ReplaceMissingTests).Assembly);
        FieldInfo english = ctx.GetType()
            .GetField("English", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        english.SetValue(ctx, new Dictionary<string, string> { ["rm_tab"] = "Tab one", ["rm_btn"] = "Press me" });
    }

    [TearDown]
    public void Reset()
    {
        ModAssembly.Call(ContextsType, "ResetAllForTests");
    }

    private static string Replace(string s)
    {
        return (string)ModAssembly.Call(ContextsType, "ReplaceMissing", s);
    }

    [TestCase("", "")]
    [TestCase("plain", "plain")]
    [TestCase("[rm_tab]", "Tab one")]
    [TestCase("[rm_tab]: [rm_btn]", "Tab one: Press me")]
    [TestCase("before [rm_btn] after", "before Press me after")]
    [TestCase("[unknown_key]", "[unknown_key]")]
    [TestCase("[rm_tab] and [unknown]", "Tab one and [unknown]")]
    [TestCase("[rm_tab", "[rm_tab")]
    [TestCase("[]", "[]")]
    [TestCase("[[rm_tab]]", "[Tab one]")]
    [TestCase("x [ y ] z", "x [ y ] z")]
    public void ReplaceMissing(string input, string expected)
    {
        Assert.That(Replace(input), Is.EqualTo(expected));
    }

    [Test]
    public void Null_StaysNull()
    {
        Assert.That(Replace(null), Is.Null);
    }
}
