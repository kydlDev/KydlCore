// ErrorListener.cs - D-176: hears every BepInEx log line (any thread) for : the lab's "Test state reset." line marks a
// new test, an

using System;
using BepInEx.Logging;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Domain;

namespace KydlCore.Features.Diagnostics.Infrastructure;

/// <summary>
///     D-176: hears every BepInEx log line (any thread) for <see cref="ErrorWatch" />: the lab's "Test state reset."
///     line marks a new test, an error / fatal line is handed on to be counted when it belongs to a KydlDev mod. It
///     never logs itself (that would call this listener again).
/// </summary>
internal sealed class ErrorListener : ILogListener
{
    /// <summary>Called by BepInEx for every log line.</summary>
    public void LogEvent(object sender, LogEventArgs eventArgs)
    {
        if (eventArgs == null || eventArgs.Source == null)
        {
            return;
        }

        try
        {
            string source = eventArgs.Source.SourceName;
            string text = Convert.ToString(eventArgs.Data);
            if (TriggerRules.IsLabReset(source, text))
            {
                ErrorWatch.LabReset();
            }
            else if ((eventArgs.Level & (LogLevel.Error | LogLevel.Fatal)) != 0)
            {
                ErrorWatch.Seen(source, eventArgs.Level.ToString(), text);
            }
            else
            {
                // no other case needs anything here
            }
        }
        catch (InvalidOperationException e)
        {
            // a mod context list changed while it was read: this line is not counted
            CaughtLog.Report("ErrorListener.LogEvent", e);
        }
        catch (Exception e)
        {
            // last resort: the counter must never break the game's logging
            CaughtLog.Report("ErrorListener.LogEvent", e);
        }
    }

    /// <summary>Nothing to release.</summary>
    public void Dispose()
    {
        // the listener holds no resources
    }
}
