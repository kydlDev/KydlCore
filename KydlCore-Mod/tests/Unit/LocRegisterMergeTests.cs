// LocRegisterMergeTests.cs - the loc register merge tests

using System.Collections.Generic;
using System.Reflection;

namespace KydlCore.Tests.Unit;

/// 1.2.4 (user 2026-12-11, game in French: all of SteveTheTroll's texts showed as [key]): a mod that registers two
/// English tables keeps both; the second used to replace the first, so after a language change only the last table was
/// put back into the game.
public class LocRegisterMergeTests
{
    private const string ContextsType = "KydlCore.Common.ModContexts";
    private const string LocType = "KydlCore.Common.Loc";

    [SetUp]
    public void Reset()
    {
        ModAssembly.Call(ContextsType, "ResetAllForTests");
    }

    [TearDown]
    public void Clean()
    {
        ModAssembly.Call(ContextsType, "ResetAllForTests");
    }

    private static object Ctx()
    {
        return ModAssembly.Call(ContextsType, "For", typeof(LocRegisterMergeTests).Assembly);
    }

    private static Dictionary<string, string> English(object ctx)
    {
        return (Dictionary<string, string>)ctx.GetType()
            .GetField("English", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(ctx);
    }

    [Test]
    public void TwoTables_OfOneMod_AreBothKept()
    {
        object ctx = Ctx();
        var ui = new Dictionary<string, string> { ["a_one"] = "One", ["a_two"] = "Two" };
        var hub = new Dictionary<string, string> { ["h_one"] = "Hub one" };
        Assert.That(ModAssembly.Call(LocType, "Register", ctx, ui), Is.True);
        Assert.That(ModAssembly.Call(LocType, "Register", ctx, hub), Is.True);
        Dictionary<string, string> all = English(ctx);
        Assert.That(all.Count, Is.EqualTo(3));
        Assert.That(all["a_one"], Is.EqualTo("One"));
        Assert.That(all["h_one"], Is.EqualTo("Hub one"));
        Assert.That(ui.Count, Is.EqualTo(2), "the caller's own table is not changed");
    }

    [Test]
    public void SameKeyAgain_TakesTheNewerText()
    {
        object ctx = Ctx();
        ModAssembly.Call(LocType, "Register", ctx, new Dictionary<string, string> { ["k"] = "old" });
        ModAssembly.Call(LocType, "Register", ctx, new Dictionary<string, string> { ["k"] = "new" });
        Assert.That(English(ctx)["k"], Is.EqualTo("new"));
    }
}
