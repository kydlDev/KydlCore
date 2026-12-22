// KeyReadLogTests.cs - KydlCore 1.3.0 (user 2026-12-19): the pure part of the key observer and the hand-written list of
// fixed keys of other mods.

using System;
using System.Collections;
using System.Linq;
using System.Reflection;

namespace KydlCore.Tests.Unit;

[TestFixture]
public class KeyReadLogTests
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
                                     BindingFlags.NonPublic;

    private static readonly Type Log = ModAssembly.Type("KydlCore.Features.Hub.Domain.KeyReadLog");
    private static readonly Type Clash = ModAssembly.Type("KydlCore.Features.Hub.Domain.ObservedClash");
    private static readonly Type Known = ModAssembly.Type("KydlCore.Features.Hub.Domain.KnownKeys");

    private static object NewLog()
    {
        return Activator.CreateInstance(Log, true);
    }

    private static int Record(object log, int frame, string key, string mod, string context = null, bool ours = true)
    {
        return ((IEnumerable)Log.GetMethod("Record", Any).Invoke(log, new object[] { frame, key, mod, context, ours }))
            .Cast<object>().Count();
    }

    [Test]
    public void Record_OnePluginAlone_IsNoPair()
    {
        Assert.That(Record(NewLog(), 1, "E", "A"), Is.EqualTo(0));
    }

    [Test]
    public void Record_TwoPluginsInTheSameFrame_IsOnePair()
    {
        object log = NewLog();
        Record(log, 5, "E", "A");
        Assert.That(Record(log, 5, "E", "B"), Is.EqualTo(1));
    }

    [Test]
    public void Record_NeitherPluginIsOurs_IsNoPair()
    {
        object log = NewLog();
        Record(log, 5, "E", "A", null, false);
        Assert.That(Record(log, 5, "E", "B", null, false), Is.EqualTo(0));
    }

    [Test]
    public void Record_DifferentSituations_IsNoPair()
    {
        object log = NewLog();
        Record(log, 5, "E", "A", "Smelter");
        Assert.That(Record(log, 5, "E", "B", "Pump", false), Is.EqualTo(0));
    }

    [Test]
    public void Record_SameSituationOrOneUnknown_IsAPair()
    {
        object log = NewLog();
        Record(log, 5, "E", "A", "Smelter");
        Assert.That(Record(log, 5, "E", "B", "Smelter", false), Is.EqualTo(1));
        Record(log, 6, "F", "A", "Smelter");
        Assert.That(Record(log, 6, "F", "C", null, false), Is.EqualTo(1));
    }

    [Test]
    public void Record_TwoPluginsInOtherFrames_IsNoPair()
    {
        object log = NewLog();
        Record(log, 5, "E", "A");
        Assert.That(Record(log, 6, "E", "B"), Is.EqualTo(0));
    }

    [Test]
    public void Record_TwoPluginsOnOtherKeys_IsNoPair()
    {
        object log = NewLog();
        Record(log, 5, "E", "A");
        Assert.That(Record(log, 5, "F", "B"), Is.EqualTo(0));
    }

    [Test]
    public void Record_TheSamePairAgain_IsReportedOnce()
    {
        object log = NewLog();
        Record(log, 5, "E", "A");
        Record(log, 5, "E", "B");
        Record(log, 9, "E", "B");
        Assert.That(Record(log, 9, "E", "A"), Is.EqualTo(0));
    }

    [Test]
    public void Record_AStoredPair_IsNotReportedAgain()
    {
        object log = NewLog();
        Log.GetMethod("Remember", Any).Invoke(log, new object[] { "E|A|B||" });
        Record(log, 5, "E", "B");
        Assert.That(Record(log, 5, "E", "A"), Is.EqualTo(0));
    }

    [TestCase("E|A|B", true)]
    [TestCase("E|A|B|Smelter|", true)]
    [TestCase("E|A|B|Smelter|Pump", true)]
    [TestCase("E|A", false)]
    [TestCase("", false)]
    [TestCase("E||B", false)]
    public void Parse_OnlyAFullLineIsAPair(string line, bool ok)
    {
        object parsed = Log.GetMethod("Parse", Any).Invoke(null, new object[] { line });
        Assert.That(parsed != null, Is.EqualTo(ok));
        if (ok)
        {
            Assert.That(Clash.GetProperty("Line", Any).GetValue(parsed),
                Is.EqualTo(line.Split('|').Length == 3 ? line + "||" : line));
        }
    }

    [Test]
    public void KnownKeys_ShiftFillFromStorage_IsListedOnlyForItsOwnPlugin()
    {
        MethodInfo method = Known.GetMethod("For", Any);
        Assert.That(((IEnumerable)method.Invoke(null, new object[] { "digi.valheim.shiftfillfromstorage", null }))
            .Cast<object>()
            .Count(), Is.EqualTo(1));
        Assert.That(((IEnumerable)method.Invoke(null, new object[] { "some.other.mod", null })).Cast<object>().Count(),
            Is.EqualTo(0));
    }

    [TestCase("a.b | Mod | Does x | Alt+F | stations", true)]
    [TestCase("a.b|Mod|Does x|F9", true)]
    [TestCase("# a.b | Mod | Does x | F9", false)]
    [TestCase("a.b | Mod | Does x", false)]
    [TestCase("a.b | Mod | | F9", false)]
    [TestCase("", false)]
    public void Parse_KnownKeyLine(string line, bool ok)
    {
        object key = Known.GetMethod("Parse", Any).Invoke(null, new object[] { line });
        Assert.That(key != null, Is.EqualTo(ok));
    }
}
