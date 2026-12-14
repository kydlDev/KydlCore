// ErrorWatch.cs - D-176: counts every error / fatal log line of a KydlDev mod (any source: also "Unity Log" exceptions
// whose sta

using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Domain;

namespace KydlCore.Features.Diagnostics.Infrastructure;

/// <summary>
///     D-176: counts every error / fatal log line of a KydlDev mod (any source: also "Unity Log" exceptions whose stack
///     names our types, see <see cref="ErrorRules" />), with no buffer limit. The count is marked at every lab test's
///     end ("Test state reset.")
///     and by the kc.errorMark hook;
///     the hook kc.errorsThisTest answers "errors 0" or the number and the first error since the mark.
///     <see cref="ErrorListener" /> hears the lines for the whole game start (Plugin.Awake). The lines this class logs
///     are Verbose: never an error, so they are never counted or looped.
/// </summary>
internal static class ErrorWatch
{
    private const int KeepMax = 20;
    private static readonly object Gate = new();

    private static readonly List<string>
        Since = new(); // the errors since the mark (first lines + our frame), at most KeepMax

    private static int _total, _sinceMark;
    private static ErrorListener _listener;

    /// <summary>All errors of our mods since the game started.</summary>
    internal static int Total
    {
        get
        {
            lock (Gate)
            {
                return _total;
            }
        }
    }

    /// <summary>Starts listening (once per game start). Expected outcome: the listener is registered.</summary>
    internal static bool Install()
    {
        if (_listener == null)
        {
            _listener = new ErrorListener();
            Logger.Listeners.Add(_listener);
        }

        bool installed = Logger.Listeners.Contains(_listener);
        ModLog.Verbose(
            $"ErrorWatch.Install: listening {installed} (errors of KydlDev mods counted from every log source)");
        return installed;
    }

    /// <summary>Stops listening (plugin unload). Expected outcome: the listener is gone.</summary>
    internal static bool Uninstall()
    {
        if (_listener != null)
        {
            Logger.Listeners.Remove(_listener);
        }

        bool gone = _listener == null || !Logger.Listeners.Contains(_listener);
        _listener = null;
        ModLog.Verbose(
            $"ErrorWatch.Uninstall: listener gone {gone}, {Total} error(s) of KydlDev mods seen this game start");
        return gone;
    }

    /// <summary>
    ///     A new test starts: the errors seen so far no longer count. Returns the number of errors that were dropped
    ///     from the mark.
    /// </summary>
    internal static int Mark(string why)
    {
        int dropped;
        lock (Gate)
        {
            dropped = _sinceMark;
            _sinceMark = 0;
            Since.Clear();
        }

        ModLog.Verbose($"ErrorWatch.Mark ({why}): {dropped} error(s) before the mark no longer count");
        return dropped;
    }

    /// <summary>
    ///     The lab's "Test state reset." line: the next test starts with no errors. Returns the number dropped.
    /// </summary>
    internal static int LabReset()
    {
        return Mark("lab test reset");
    }

    /// <summary>
    ///     An error / fatal line (from the listener): counted when it belongs to a KydlDev mod. Returns whether it was
    ///     counted.
    /// </summary>
    internal static bool Seen(string source, string level, string text)
    {
        string[] mods = ModNames();
        bool ours = ErrorRules.IsOurs(source, text, mods);
        if (!ours)
        {
            ModLog.Verbose($"ErrorWatch.Seen: {level} line of '{source}' is not from a KydlDev mod - not counted");
            return ours;
        }

        string shown = $"[{level}:{source}] {Short(text, mods)}";
        int n;
        lock (Gate)
        {
            _total++;
            n = ++_sinceMark;
            if (Since.Count < KeepMax)
            {
                Since.Add(shown);
            }
        }

        ModLog.Verbose($"ErrorWatch.Seen: error {n} of this test counted - {shown}");
        return ours;
    }

    /// <summary>
    ///     "errors 0", or "errors N; first: ..." with the first error since the mark (its first line and the first
    ///     frame of our code).
    /// </summary>
    internal static string SinceMarkText()
    {
        int n;
        string first;
        lock (Gate)
        {
            n = _sinceMark;
            first = Since.FirstOrDefault();
        }

        string text = n == 0 ? "errors 0" : $"errors {n}; first: {first}";
        ModLog.Verbose($"ErrorWatch.SinceMarkText: {text} ({Total} since the game started)");
        return text;
    }

    // the mod names (log sources) and their assembly names (root namespaces) of every KydlDev mod that uses KydlCore
    private static string[] ModNames()
    {
        string[] names = ModContexts.Names().Concat(ModContexts.AssemblyNames()).Distinct().ToArray();
        ModLog.Verbose($"ErrorWatch.ModNames: {names.Length} name(s)");
        return names;
    }

    private static string Short(string text, string[] mods)
    {
        string[] lines = (text ?? "").Split('\n');
        string frame = lines.Skip(1).Select(l => l.Trim())
            .FirstOrDefault(l => mods.Any(m => ErrorRules.NamesType(l, m)));
        string first = ErrorRules.FirstLine(lines[0], 160);
        string shown = frame == null ? first : $"{first} at {ErrorRules.FirstLine(frame, 160)}";
        ModLog.Verbose($"ErrorWatch.Short: {(frame == null ? "no frame of our code" : "our frame found")}");
        return shown;
    }
}
