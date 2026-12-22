// ModLogListenerTests.cs - a listener of the log's events that throws never breaks the log, and is reported.

using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;

namespace KydlCore.Tests.Unit;

/// <summary>
///     The flight recorder listens to ModLog's NoteWritten and CheckOffWritten. A listener that throws must not take
///     the game down, and its error has to be in the log with its type and message (user rule 2026-12-14). Also the
///     edges of the webhook address filter.
/// </summary>
[TestFixture]
public sealed class ModLogListenerTests : IDisposable
{
    [SetUp]
    public void SetUp()
    {
        ModAssembly.Call(ContextsType, "ResetAllForTests");
        _listener = new CaptureListener();
        _source = new ManualLogSource("KydlCoreListenerTest");
        Logger.Listeners.Add(_listener);
        Logger.Sources.Add(_source);
        ModAssembly.Call(LogType, "Init", _source, "KydlCore", (Func<bool>)(() => true));
        _context = ModAssembly.Type(ContextsType).GetMethod("AnyInitialisedForTests", Any).Invoke(null, null);
    }

    [TearDown]
    public void TearDown()
    {
        Logger.Sources.Remove(_source);
        Logger.Listeners.Remove(_listener);
        Dispose();
        ModAssembly.Call(ContextsType, "ResetAllForTests");
    }

    private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public |
                                     BindingFlags.NonPublic;

    private const string LogType = "KydlCore.Common.ModLog";
    private const string ContextsType = "KydlCore.Common.ModContexts";
    private static readonly Type Log = ModAssembly.Type(LogType);
    private object _context;
    private CaptureListener _listener;
    private ManualLogSource _source;

    public void Dispose()
    {
        _source?.Dispose();
        _listener?.Dispose();
    }

    private void Raise(string method, string text)
    {
        Log.GetMethod(method, Any).Invoke(null, new[] { _context, text });
    }

    [TestCase("NoteWritten", "RaiseNote", true)]
    [TestCase("NoteWritten", "RaiseNote", false)]
    [TestCase("CheckOffWritten", "RaiseCheckOff", true)]
    [TestCase("CheckOffWritten", "RaiseCheckOff", false)]
    public void ListenerThatThrows_IsReportedAndDoesNotBreakTheLog(string eventName, string raise, bool stopping)
    {
        // each distinct text is written once per run, so the message has to be new
        string message = "listener broke " + Guid.NewGuid().ToString("N");
        Exception error = stopping ? new InvalidOperationException(message) : new ArgumentException(message);
        EventInfo ev = Log.GetEvent(eventName, Any);
        Delegate handler = EventTools.Handler(ev.EventHandlerType, _ => throw error);
        ev.GetAddMethod(true).Invoke(null, new object[] { handler });
        try
        {
            Assert.That(() => Raise(raise, "some text"), Throws.Nothing);
        }
        finally
        {
            ev.GetRemoveMethod(true).Invoke(null, new object[] { handler });
        }

        Assert.That(_listener.Lines, Has.Some.Contains("ModLog." + raise + ": caught ").And.Some.Contains(message));
    }

    [TestCase("RaiseNote")]
    [TestCase("RaiseCheckOff")]
    public void NobodyListens_NothingIsReported(string raise)
    {
        int before = _listener.Lines.Count;

        Raise(raise, "some text");

        Assert.That(_listener.Lines, Has.Count.EqualTo(before));
    }

    [TestCase("/api/webhooks/1/token", "/api/webhooks/(hidden)")]
    [TestCase("a https://x.y/api/webhooks/1/t1 b https://x.y/api/webhooks/2/t2 c",
        "a https://x.y/api/webhooks/(hidden) b https://x.y/api/webhooks/(hidden) c")]
    public void WebhookAddress_AtTheStartOrTwice_IsHidden(string entry, string written)
    {
        ModAssembly.Call(LogType, "Info", entry);

        Assert.That(_listener.Lines[_listener.Lines.Count - 1], Does.EndWith(" - " + written));
    }

    [Test]
    public void StatusLine_WithoutAName_DoesNotSilenceTheOthers()
    {
        // debug logging off: the quick refusal looks at one table that all mods share
        ModAssembly.Call(ContextsType, "ResetAllForTests");
        ModAssembly.Call(LogType, "Init", _source, "KydlCore", (Func<bool>)(() => false));
        ModAssembly.Call(LogType, "ForgetTaken");
        ModAssembly.Call(LogType, "Every", "", 60d, "text");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ModAssembly.Call(LogType, "IsDue", "", 60d), Is.False);
            Assert.That(ModAssembly.Call(LogType, "IsDue", "another line", 60d), Is.True);
        }
    }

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
}
