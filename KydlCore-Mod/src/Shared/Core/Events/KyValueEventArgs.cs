// KyValueEventArgs.cs - the data of an event that carries one value (KydlCore 1.3.0)

using System;

namespace KydlCore.Core;

/// <summary>
///     KydlCore 1.3.0. The data of an event that carries one value, for
///     <c>EventHandler&lt;KyValueEventArgs&lt;T&gt;&gt;</c> (Sonar S3906 wants every event to use the standard handler
///     shape). Expected outcome: <see cref="Value" /> is the value the event was raised with.
/// </summary>
public sealed class KyValueEventArgs<T> : EventArgs
{
    /// <summary>Makes the data of an event. Expected outcome: Value is the given value.</summary>
    public KyValueEventArgs(T value)
    {
        Value = value;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyValueEventArgs: value {CoreLog.Shown(value)}");
        }
    }

    /// <summary>The value the event was raised with.</summary>
    public T Value { get; }
}
