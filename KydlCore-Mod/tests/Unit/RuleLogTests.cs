// RuleLogTests.cs - The debug lines of a mod's pure code.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Tests.Unit;

/// <summary>The debug lines of a mod's pure code: every mod compiles this one file.</summary>
[TestFixture]
[NonParallelizable]
public class RuleLogTests
{
    private const double Long = 1000d;
    private const double Never = 0d;

    private readonly List<string> _lines = new();
    private bool _debug;

    [SetUp]
    public void Connect()
    {
        _lines.Clear();
        _debug = true;
        RuleLog.ForgetPacing();
        RuleLog.Connect(_lines.Add, () => _debug);
    }

    [TearDown]
    public void Disconnect()
    {
        RuleLog.Connect(null, null);
    }

    [Test]
    public void Connect_BothSet_IsTrue()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RuleLog.Connect(_lines.Add, () => true), Is.True);
            Assert.That(RuleLog.Connect(null, () => true), Is.False);
            Assert.That(RuleLog.IsOn(), Is.False, "no sink");
            Assert.That(RuleLog.Connect(_lines.Add, null), Is.False);
            Assert.That(RuleLog.IsOn(), Is.False, "no switch");
        });
    }

    [Test]
    public void DebugOff_NothingIsWrittenOrDue()
    {
        _debug = false;
        RuleLog.Verbose("a");
        Assert.Multiple(() =>
        {
            Assert.That(RuleLog.Every("k", Never, "b"), Is.False);
            Assert.That(RuleLog.Due("k", Never), Is.False);
            Assert.That(RuleLog.Take("k", Never), Is.False);
            Assert.That(RuleLog.Decision("k", 4), Is.EqualTo(4));
            Assert.That(_lines, Is.Empty);
        });
    }

    [Test]
    public void Verbose_WritesTheLine()
    {
        RuleLog.Verbose("a");
        Assert.That(_lines, Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public void Every_OncePerIntervalAndKey()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RuleLog.Every("k", Long, "1"), Is.True);
            Assert.That(RuleLog.Every("k", Long, "2"), Is.False);
            Assert.That(RuleLog.Every("other", Long, "3"), Is.True);
            Assert.That(RuleLog.Every("k", Never, "4"), Is.True, "the interval is over");
            Assert.That(_lines, Is.EqualTo(new[] { "1", "3", "4" }));
        });
    }

    [Test]
    public void Due_OnlyAsks_UntilEveryWrote()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RuleLog.Due("k", Long), Is.True);
            Assert.That(RuleLog.Due("k", Long), Is.True);
            Assert.That(RuleLog.Every("k", Long, "1"), Is.True);
            Assert.That(RuleLog.Due("k", Long), Is.False);
            Assert.That(RuleLog.Due("k", Never), Is.True, "the interval is over");
        });
    }

    [Test]
    public void Take_UsesTheIntervalUp_ButEveryStillWrites()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RuleLog.Take("k", Long), Is.True);
            Assert.That(RuleLog.Take("k", Long), Is.False);
            Assert.That(RuleLog.Every("k", Long, "1"), Is.True);
            Assert.That(RuleLog.Take("k", Never), Is.True, "the interval is over");
        });
    }

    [Test]
    public void Decision_GivesTheValueBack_AndWritesItOnce()
    {
        int sum = RuleLog.Decision("Rules.Pick", 3) + RuleLog.Decision("Rules.Pick", 4);
        Assert.Multiple(() =>
        {
            Assert.That(sum, Is.EqualTo(7));
            Assert.That(_lines, Is.EqualTo(new[] { "Rules.Pick: returns 3" }));
        });
    }

    [Test]
    public void ForgetPacing_EveryKeyIsDueAgain()
    {
        RuleLog.Every("k", Long, "1");
        RuleLog.Take("t", Long);
        Assert.Multiple(() =>
        {
            Assert.That(RuleLog.ForgetPacing(), Is.True);
            Assert.That(RuleLog.Every("k", Long, "2"), Is.True);
            Assert.That(RuleLog.Take("t", Long), Is.True);
        });
    }

    [Test]
    public void ManyKeys_TheTableStartsAgain()
    {
        bool all = Enumerable.Range(0, 4000).All(i => RuleLog.Every($"key {i}", Long, "x"));
        bool refused = RuleLog.Every("key 0", Long, "x");
        bool one = RuleLog.Every("key 4000", Long, "x");
        Assert.Multiple(() =>
        {
            Assert.That(all, Is.True);
            Assert.That(refused, Is.False);
            Assert.That(one, Is.True);
            Assert.That(RuleLog.Every("key 0", Long, "x"), Is.True, "forgotten with the full table");
        });
    }

    [Test]
    public void Shown_IsOneShortLine()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RuleLog.Shown(null), Is.EqualTo("null"));
            Assert.That(RuleLog.Shown("a\nb"), Is.EqualTo("a | b"));
            Assert.That(RuleLog.Shown("CHECK OFF"), Is.EqualTo("CHECK_OFF"));
        });
    }
}
