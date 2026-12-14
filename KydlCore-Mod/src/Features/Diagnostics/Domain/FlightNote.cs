// FlightNote.cs - One line of the flight recorder's timeline: a state change, a decision, a test result, a CHECK OFF,
// or one env

using System;
using KydlCore.Core;

namespace KydlCore.Features.Diagnostics.Domain;

/// <summary>
///     One line of the flight recorder's timeline: a state change, a decision, a test result, a CHECK OFF, or one
///     environment sample (frame rate, simulation area, quality). Pure data.
/// </summary>
internal readonly struct FlightNote : IEquatable<FlightNote>
{
    /// <summary>Creates a note.</summary>
    internal FlightNote(double time, string source, string text)
    {
        if (CoreLog.Due("FlightNote.FlightNote", CoreLog.Brief))
        {
            CoreLog.Every("FlightNote.FlightNote", CoreLog.Brief,
                $"FlightNote.FlightNote(time={CoreLog.Shown(time)}, source={CoreLog.Shown(source)}, " +
                $"text={CoreLog.Shown(text)})");
        }

        Time = time;
        Source = source ?? "";
        Text = text ?? "";
    }

    /// <summary>Seconds on the recorder's clock.</summary>
    internal double Time { get; }

    /// <summary>Who wrote it (a mod name, "TestLab", "env"); never null.</summary>
    internal string Source { get; }

    /// <summary>The text; never null.</summary>
    internal string Text { get; }

    /// <summary>Value equality (S3898).</summary>
    bool IEquatable<FlightNote>.Equals(FlightNote other)
    {
        return Time.CompareTo(other.Time) == 0 && Equals(Source, other.Source) && Equals(Text, other.Text);
    }

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        return obj is FlightNote other && ((IEquatable<FlightNote>)this).Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return unchecked((Time.GetHashCode() * 397) ^ ((Source?.GetHashCode() ?? 0) * 397) ^
                         (Text?.GetHashCode() ?? 0));
    }
}
