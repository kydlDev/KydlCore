// KyAdminRulesTests.cs - the admin list is read the way the server reads it; the server's answer wins on a client.

using KydlCore.Core;

namespace KydlCore.Tests.Unit;

public class KyAdminRulesTests
{
    private const string Me = "Steam_76561198000000001";
    private const string MyNumber = "76561198000000001";

    [Test]
    public void ListNames_BareSteamNumber_NamesTheSteamPlayer()
    {
        Assert.That(KyAdminRules.ListNames(new[] { MyNumber }, Me), Is.True,
            "adminlist.txt usually holds the bare number - the game's own client check misses this case");
    }

    [Test]
    public void ListNames_AcceptsTheFormsTheServerAccepts()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyAdminRules.ListNames(new[] { Me }, Me), Is.True, "the full id");
            Assert.That(KyAdminRules.ListNames(new[] { "  " + MyNumber + " " }, Me), Is.True, "lines are trimmed");
            Assert.That(KyAdminRules.ListNames(new[] { "// admins", "", null, MyNumber }, Me), Is.True,
                "other lines do not stop the search");
            Assert.That(KyAdminRules.ListNames(new[] { Me }, MyNumber), Is.True,
                "an id without a prefix counts as a Steam id");
            Assert.That(KyAdminRules.ListNames(new[] { "Xbox_123" }, "Xbox_123"), Is.True, "other platforms: full id");
        }
    }

    [Test]
    public void ListNames_RefusesOtherPlayersAndEmptyInput()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyAdminRules.ListNames(new[] { "76561198000000002" }, Me), Is.False, "another number");
            Assert.That(KyAdminRules.ListNames(new[] { "123" }, "Xbox_123"), Is.False,
                "a bare number is a Steam id, not an Xbox id");
            Assert.That(KyAdminRules.ListNames(new[] { "7656119800000000" }, Me), Is.False, "no partial match");
            Assert.That(KyAdminRules.ListNames(new[] { "" }, ""), Is.False, "an empty id is nobody");
            Assert.That(KyAdminRules.ListNames(new[] { "Steam_" }, "Steam_"), Is.True,
                "the exact same text still matches (the server does the same)");
            Assert.That(KyAdminRules.ListNames(new string[0], Me), Is.False);
            Assert.That(KyAdminRules.ListNames(null, Me), Is.False);
            Assert.That(KyAdminRules.ListNames(new[] { MyNumber }, null), Is.False);
        }
    }

    [Test]
    public void LocalIsAdmin_ServerAnswerWinsOverTheList()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyAdminRules.LocalIsAdmin(true, false, false), Is.True, "the server / host always");
            Assert.That(KyAdminRules.LocalIsAdmin(false, true, false), Is.True, "the server said yes");
            Assert.That(KyAdminRules.LocalIsAdmin(false, false, true), Is.False, "the server said no");
            Assert.That(KyAdminRules.LocalIsAdmin(false, null, true), Is.True, "no answer yet: the list");
            Assert.That(KyAdminRules.LocalIsAdmin(false, null, false), Is.False);
        }
    }

    [Test]
    public void FullId_AddsTheSteamPrefixToABareNumber()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KyAdminRules.FullId(MyNumber), Is.EqualTo(Me));
            Assert.That(KyAdminRules.FullId(" " + Me + " "), Is.EqualTo(Me));
            Assert.That(KyAdminRules.FullId("Xbox_123"), Is.EqualTo("Xbox_123"));
            Assert.That(KyAdminRules.FullId(""), Is.Empty);
            Assert.That(KyAdminRules.FullId(null), Is.Empty);
        }
    }
}
