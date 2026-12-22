// ModLogEventArgs.cs - the data of the ModLog events that the flight recorder listens to (KydlCore 1.3.0)

using System;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     KydlCore 1.3.0. The data of <c>ModLog.CheckOffWritten</c> and <c>ModLog.NoteWritten</c>: the mod context and the
///     text of the line. Internal: only the flight recorder listens. Expected outcome: Context and Text are the given
///     values.
/// </summary>
internal sealed class ModLogEventArgs : EventArgs
{
    internal ModLogEventArgs(ModContext context, string text)
    {
        Context = context;
        Text = text;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"ModLogEventArgs: {CoreLog.Shown(text)}");
        }
    }

    internal ModContext Context { get; }
    internal string Text { get; }
}
