// ModLogDiagnosticsTests.cs - ModLog.State / Decision / Every / IsDue (user, 2026-11-06: diagnostics from the start):
// debug lines in the log

using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;

namespace KydlCore.Tests.Unit;

/// <summary>
///     ModLog.State / Decision / Every / IsDue (user, 2026-11-06: diagnostics from the start): debug lines in the log,
///     their return values, and the throttle of Every. Reached by reflection in the built DLL, like ModLogTests.
/// </summary>
[TestFixture]
public sealed class ModLogDiagnosticsTests : IDisposable
{
    [SetUp]
    public void SetUp()
    {
        ModAssembly.Call(ContextsType, "ResetAllForTests");
        _debug = true;
        _listener = new CaptureListener();
        _source = new ManualLogSource("KydlCoreDiagTest");
        Logger.Listeners.Add(_listener);
        Logger.Sources.Add(_source);
        ModAssembly.Call(LogType, "Init", _source, "KydlCore", (Func<bool>)(() => _debug));
    }

    [TearDown]
    public void TearDown()
    {
        Logger.Sources.Remove(_source);
        Logger.Listeners.Remove(_listener);
        _source.Dispose();
        _listener.Dispose();
        ModAssembly.Call(ContextsType, "ResetAllForTests");
    }

    public void Dispose()
    {
        _source?.Dispose();
        _listener?.Dispose();
    }

    private const string LogType = "KydlCore.Common.ModLog";
    private const string ContextsType = "KydlCore.Common.ModContexts";

    private sealed class CaptureListener : ILogListener
    {
        public readonly List<string> Lines = new();

        public void LogEvent(object sender, LogEventArgs eventArgs)
        {
            Lines.Add(Convert.ToString(eventArgs.Data));
        }

        public void Dispose()
        {
        }
    }

    private CaptureListener _listener;
    private ManualLogSource _source;
    private bool _debug;

    private List<string> Written()
    {
        return _listener.Lines.Skip(1).ToList();
    } // after the session marker

    [Test]
    public void State_WritesFromToAndReason_ReturnsWhetherItChanged()
    {
        bool changed =
            (bool)ModAssembly.Call(LogType, "State", "guard", "idle", "fighting", "Greyling attacks the owner");
        bool same = (bool)ModAssembly.Call(LogType, "State", "guard", "idle", "idle", null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(changed, Is.True);
            Assert.That(same, Is.False);
            Assert.That(Written()[0], Does.EndWith("STATE guard: idle -> fighting (Greyling attacks the owner)"));
            Assert.That(Written()[1], Does.EndWith("STATE guard: idle -> idle"));
        }
    }

    /// While no mod writes debug lines a taken key is refused before the calling mod is looked up; the answers stay the
    /// same as with the lookup.
    [Test]
    public void Every_DebugOff_TakesAKeyOncePerInterval()
    {
        _debug = false;
        bool dueBefore = (bool)ModAssembly.Call(LogType, "IsDue", "quiet.key", 60d);
        bool first = (bool)ModAssembly.Call(LogType, "Every", "quiet.key", 60d, "one");
        bool second = (bool)ModAssembly.Call(LogType, "Every", "quiet.key", 60d, "two");
        bool dueAfter = (bool)ModAssembly.Call(LogType, "IsDue", "quiet.key", 60d);
        bool other = (bool)ModAssembly.Call(LogType, "IsDue", "another.key", 60d);
        bool noInterval = (bool)ModAssembly.Call(LogType, "Every", "quiet.key", 0d, "three");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dueBefore, Is.True);
            Assert.That(first, Is.True);
            Assert.That(second, Is.False);
            Assert.That(dueAfter, Is.False);
            Assert.That(other, Is.True);
            Assert.That(noInterval, Is.True);
            Assert.That(Written(), Is.Empty);
        }
    }

    [Test]
    public void SwitchingDebugOn_WritesTheNextLine_AtOnce()
    {
        _debug = false;
        ModAssembly.Call(LogType, "Verbose", "not written");
        _debug = true;
        ModAssembly.Call(LogType, "Verbose", "written");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Written(), Has.Count.EqualTo(1));
            Assert.That(Written()[0], Does.EndWith("written"));
        }
    }

    [Test]
    public void State_DebugOff_WritesNothing()
    {
        _debug = false;

        ModAssembly.Call(LogType, "State", "guard", "idle", "fighting", "why");

        Assert.That(Written(), Is.Empty);
    }

    [Test]
    public void Decision_WritesInputs_ReturnsTheOutcome()
    {
        string outcome = (string)ModAssembly.Call(LogType, "Decision", "next target", "Beech1", "ordered source, 12 m");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo("Beech1"));
            Assert.That(Written()[0], Does.EndWith("DECISION next target -> Beech1 (ordered source, 12 m)"));
        }
    }

    [Test]
    public void Decision_NullOutcome_IsWrittenAsNone()
    {
        ModAssembly.Call(LogType, "Decision", "next target", null, null);

        Assert.That(Written()[0], Does.EndWith("DECISION next target -> (none)"));
    }

    [Test]
    public void Every_FirstCallIsDue_SecondAtOnceIsNot()
    {
        bool first = (bool)ModAssembly.Call(LogType, "Every", "chase", 60.0, "speed 3 m/s");
        bool second = (bool)ModAssembly.Call(LogType, "Every", "chase", 60.0, "speed 4 m/s");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.True);
            Assert.That(second, Is.False);
            Assert.That(Written(), Has.Count.EqualTo(1));
            Assert.That(Written()[0], Does.EndWith("STATUS chase: speed 3 m/s"));
        }
    }

    [Test]
    public void Every_OtherKeys_HaveTheirOwnSlot()
    {
        ModAssembly.Call(LogType, "Every", "chase", 60.0, "a");

        Assert.That((bool)ModAssembly.Call(LogType, "Every", "farm", 60.0, "b"), Is.True);
    }

    [Test]
    public void Every_ZeroSeconds_IsAlwaysDue()
    {
        ModAssembly.Call(LogType, "Every", "tick", 0.0, "a");

        Assert.That((bool)ModAssembly.Call(LogType, "Every", "tick", 0.0, "b"), Is.True);
    }

    [Test]
    public void Every_DebugOff_StillTakesTheSlot_ButWritesNothing()
    {
        _debug = false;

        bool due = (bool)ModAssembly.Call(LogType, "Every", "chase", 60.0, "a");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(due, Is.True, "the flight recorder gets the line even with the debug log off");
            Assert.That(Written(), Is.Empty);
            Assert.That((bool)ModAssembly.Call(LogType, "IsDue", "chase", 60.0), Is.False);
        }
    }

    [Test]
    public void IsDue_DoesNotUseUpTheSlot()
    {
        ModAssembly.Call(LogType, "IsDue", "chase", 60.0);

        Assert.That((bool)ModAssembly.Call(LogType, "Every", "chase", 60.0, "a"), Is.True);
    }
}
