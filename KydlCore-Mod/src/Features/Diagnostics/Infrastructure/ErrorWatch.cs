using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Domain;

namespace KydlCore.Features.Diagnostics.Infrastructure;

/// <summary>
/// D-176: counts every error / fatal log line of a KydlDev mod (any source: also "Unity Log" exceptions whose stack names our types, see
/// <see cref="ErrorRules"/>), with no buffer limit. The count is marked at every lab test's end ("Test state reset.") and by the kc.errorMark hook;
/// the hook kc.errorsThisTest answers "errors 0" or the number and the first error since the mark. Registered for the whole game start
/// (Plugin.Awake); it never logs from inside the listener (that would call it again).
/// </summary>
internal sealed class ErrorWatch : ILogListener
{
    static readonly object Gate = new();
    static readonly List<string> Since = new();     // the errors since the mark (first lines + our frame), at most KeepMax
    const int KeepMax = 20;
    static int _total, _sinceMark;
    static ErrorWatch _instance;

    /// <summary>All errors of our mods since the game started.</summary>
    internal static int Total { get { lock (Gate) { return _total; } } }

    /// <summary>Starts listening (once per game start). Expected outcome: the listener is registered.</summary>
    internal static bool Install()
    {
        if (_instance == null)
        {
            _instance = new ErrorWatch();
            Logger.Listeners.Add(_instance);
        }
        bool installed = Logger.Listeners.Contains(_instance);
        ModLog.Verbose($"ErrorWatch.Install: listening {installed} (errors of KydlDev mods counted from every log source)");
        return installed;
    }

    /// <summary>Stops listening (plugin unload). Expected outcome: the listener is gone.</summary>
    internal static bool Uninstall()
    {
        if (_instance != null) Logger.Listeners.Remove(_instance);
        bool gone = _instance == null || !Logger.Listeners.Contains(_instance);
        _instance = null;
        return gone;
    }

    /// <summary>A new test starts: the errors seen so far no longer count. Returns the number of errors that were dropped from the mark.</summary>
    internal static int Mark(string why)
    {
        int dropped;
        lock (Gate) { dropped = _sinceMark; _sinceMark = 0; Since.Clear(); }
        if (dropped > 0) ModLog.Verbose($"ErrorWatch.Mark ({why}): {dropped} error(s) before the mark no longer count");
        return dropped;
    }

    /// <summary>"errors 0", or "errors N; first: ..." with the first error since the mark (its first line and the first frame of our code).</summary>
    internal static string SinceMarkText()
    {
        int n;
        string first;
        lock (Gate) { n = _sinceMark; first = Since.FirstOrDefault(); }
        string text = n == 0 ? "errors 0" : $"errors {n}; first: {first}";
        ModLog.Verbose($"ErrorWatch.SinceMarkText: {text} ({Total} since the game started)");
        return text;
    }

    /// <summary>Called by BepInEx for every log line, on any thread.</summary>
    public void LogEvent(object sender, LogEventArgs eventArgs)
    {
        if (eventArgs?.Source == null) return;
        try
        {
            string source = eventArgs.Source.SourceName;
            string text = Convert.ToString(eventArgs.Data);
            if (TriggerRules.IsLabReset(source, text)) { lock (Gate) { _sinceMark = 0; Since.Clear(); } return; }
            if ((eventArgs.Level & (LogLevel.Error | LogLevel.Fatal)) == 0) return;
            string[] mods = ModNames();
            if (!ErrorRules.IsOurs(source, text, mods)) return;
            string shown = $"[{eventArgs.Level}:{source}] {Short(text, mods)}";
            lock (Gate)
            {
                _total++;
                _sinceMark++;
                if (Since.Count < KeepMax) Since.Add(shown);
            }
        }
        catch (InvalidOperationException)
        {
            // a mod context list changed while it was read: this line is not counted; logging here would call the listener again
        }
        catch (Exception)
        {
            // last resort: the counter must never break the game's logging (and cannot log from here)
        }
    }

    // the mod names (log sources) and their assembly names (root namespaces) of every KydlDev mod that uses KydlCore
    static string[] ModNames() => ModContexts.Names().Concat(ModContexts.AssemblyNames()).Distinct().ToArray();

    static string Short(string text, string[] mods)
    {
        string[] lines = (text ?? "").Split('\n');
        string frame = lines.Skip(1).Select(l => l.Trim()).FirstOrDefault(l => mods.Any(m => ErrorRules.NamesType(l, m)));
        string first = lines[0].TrimEnd('\r');
        if (first.Length > 160) first = first.Substring(0, 160) + "...";
        return frame == null ? first : $"{first} at {(frame.Length > 160 ? frame.Substring(0, 160) + "..." : frame)}";
    }

    /// <summary>Nothing to release.</summary>
    public void Dispose()
    {
        // the listener holds no resources
    }
}
