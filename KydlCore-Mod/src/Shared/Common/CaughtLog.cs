// CaughtLog.cs - Writes the exact error of a caught exception, safe to call from the logger classes themselves

using System;
using System.Collections.Generic;
using System.IO;

namespace KydlCore.Common;

/// <summary>
///     Every caught exception is logged with its exact type and message (user rule 2026-12-14), so the catch can later
///     be narrowed to the specific exceptions that really happen. This is the one way for code that must not loop
///     through the logger (the log classes, the BepInEx listeners): a thread that is already inside Report does not
///     log again, and each distinct text is written once. Like the other loggers it does not log itself.
/// </summary>
internal static class CaughtLog
{
    private const int MaxDistinct = 200;

    private static readonly HashSet<string> Seen = new();

    [ThreadStatic] private static bool _busy;

    /// <summary>The type, message and inner exception of an error, as one line.</summary>
    internal static string Describe(Exception caught)
    {
        if (caught == null)
        {
            return "no exception";
        }

        string text = $"{caught.GetType().FullName}: {caught.Message}";
        return caught.InnerException == null ? text : $"{text} (inner {Describe(caught.InnerException)})";
    }

    /// <summary>
    ///     Writes "where: caught type: message" as a warning, once per distinct text. Expected outcome: never throws,
    ///     never logs from inside itself.
    /// </summary>
    internal static void Report(string where, Exception caught)
    {
        if (caught == null || _busy)
        {
            return;
        }

        _busy = true;
        try
        {
            string text = $"{where}: caught {Describe(caught)}";
            bool first;
            lock (Seen)
            {
                first = Seen.Count < MaxDistinct && Seen.Add(text);
            }

            if (first)
            {
                ModLog.Warn(text);
            }
        }
        catch (Exception inner)
        {
            Fallback($"CaughtLog: could not log '{where}' ({Describe(caught)}): {Describe(inner)}");
        }
        finally
        {
            _busy = false;
        }
    }

    // the log itself failed: standard error is the only place left that does not go through a log listener
    private static void Fallback(string text)
    {
        try
        {
            System.Console.Error.WriteLine(text);
        }
        catch (IOException)
        {
            // nothing is left to write to
        }
    }
}
