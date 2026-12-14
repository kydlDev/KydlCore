// FlightSample.cs - One sample of one tracked object: when (seconds on the recorder's clock), where (metres), how fast
// it moved si

using System;
using KydlCore.Core;

namespace KydlCore.Features.Diagnostics.Domain;

/// <summary>
///     One sample of one tracked object: when (seconds on the recorder's clock), where (metres), how fast it moved
///     since the sample before (metres per second) and the facts read at that moment (for example "hp 900/900, target
///     Greyling, owner me"). Pure data.
/// </summary>
internal readonly struct FlightSample : IEquatable<FlightSample>
{
    /// <summary>Creates a sample.</summary>
    internal FlightSample(double time, double x, double y, double z, double speed, string facts)
    {
        if (CoreLog.Due("FlightSample.FlightSample", CoreLog.Brief))
        {
            CoreLog.Every("FlightSample.FlightSample", CoreLog.Brief,
                $"FlightSample.FlightSample(time={CoreLog.Shown(time)}, x={CoreLog.Shown(x)}, y={CoreLog.Shown(y)}, " +
                $"z={CoreLog.Shown(z)}, speed={CoreLog.Shown(speed)}, facts={CoreLog.Shown(facts)})");
        }

        Time = time;
        X = x;
        Y = y;
        Z = z;
        Speed = speed;
        Facts = facts ?? "";
    }

    /// <summary>Seconds on the recorder's clock.</summary>
    internal double Time { get; }

    /// <summary>World position, metres.</summary>
    internal double X { get; }

    /// <summary>World position (height), metres.</summary>
    internal double Y { get; }

    /// <summary>World position, metres.</summary>
    internal double Z { get; }

    /// <summary>Metres per second since the previous sample (0 for the first one).</summary>
    internal double Speed { get; }

    /// <summary>What was read about the object at that moment; never null.</summary>
    internal string Facts { get; }

    /// <summary>Value equality (S3898).</summary>
    bool IEquatable<FlightSample>.Equals(FlightSample other)
    {
        return Time.CompareTo(other.Time) == 0 && X.CompareTo(other.X) == 0 && Y.CompareTo(other.Y) == 0 &&
               Z.CompareTo(other.Z) == 0
               && Speed.CompareTo(other.Speed) == 0 && Equals(Facts, other.Facts);
    }

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        return obj is FlightSample other && ((IEquatable<FlightSample>)this).Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return unchecked((Time.GetHashCode() * 397) ^ (X.GetHashCode() * 397) ^ (Y.GetHashCode() * 397)
                         ^ (Z.GetHashCode() * 397) ^ (Speed.GetHashCode() * 397) ^ (Facts?.GetHashCode() ?? 0));
    }
}
