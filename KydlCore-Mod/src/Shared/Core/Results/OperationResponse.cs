// OperationResponse.cs - the typed answer of a decision or command: status, value and reason.

using System;

namespace KydlCore.Core;

/// <summary>
///     Kydl.Core (Architecture V2, SteveTheTroll D-169): the typed answer of a decision or command - a status, the
///     typed value (meaningful on Success, default otherwise) and a reason for the log. A readonly struct so per-frame
///     decisions (recovery, farming) allocate nothing; game-free (no Unity / Valheim types), so every rule that returns
///     one is unit-testable.
/// </summary>
public readonly struct OperationResponse<T> : IEquatable<OperationResponse<T>>
{
    public ResponseStatus Status { get; }
    public T Value { get; }

    /// Why it ended like this (constant strings in hot paths; never null).
    public string Reason { get; }

    public OperationResponse(ResponseStatus status, T value, string reason)
    {
        if (CoreLog.Due("OperationResponse.OperationResponse", CoreLog.Brief))
        {
            CoreLog.Verbose(
                $"OperationResponse.OperationResponse (one in 2 s, D-147)(status={CoreLog.Shown(status)}, " +
                $"value={CoreLog.Shown(value)}, reason={CoreLog.Shown(reason)})");
        }

        Status = status;
        Value = value;
        Reason = reason ?? "";
    }

    public bool IsSuccess => Status == ResponseStatus.Success;

    /// Success without a reason.
    public static OperationResponse<T> Success(T value)
    {
        if (CoreLog.Due("OperationResponse.Success(value)", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.Success (one in 2 s, D-147): value={CoreLog.Shown(value)}, no reason");
        }

        return Success(value, "");
    }

    public static OperationResponse<T> Success(T value, string reason)
    {
        if (CoreLog.Due("OperationResponse.Success", CoreLog.Brief))
        {
            CoreLog.Verbose(
                $"OperationResponse.Success (one in 2 s, D-147): returns Success(value={CoreLog.Shown(value)}, " +
                $"reason={CoreLog.Shown(reason)})");
        }

        return new OperationResponse<T>(ResponseStatus.Success, value, reason);
    }

    public static OperationResponse<T> Rejected(string reason)
    {
        if (CoreLog.Due("OperationResponse.Rejected", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.Rejected (one in 2 s, D-147): returns Rejected(reason={reason})");
        }

        return new OperationResponse<T>(ResponseStatus.Rejected, default, reason);
    }

    public static OperationResponse<T> Ignored(string reason)
    {
        if (CoreLog.Due("OperationResponse.Ignored", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.Ignored (one in 2 s, D-147): returns Ignored(reason={reason})");
        }

        return new OperationResponse<T>(ResponseStatus.Ignored, default, reason);
    }

    public static OperationResponse<T> Failed(string reason)
    {
        if (CoreLog.Due("OperationResponse.Failed", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.Failed (one in 2 s, D-147): returns Failed(reason={reason})");
        }

        return new OperationResponse<T>(ResponseStatus.Failed, default, reason);
    }

    /// The same outcome with another value type (a rejected validation passed on by a pipeline). Expected outcome: same
    /// status and reason, default value.
    public OperationResponse<TOther> As<TOther>()
    {
        if (CoreLog.Due("OperationResponse.As", CoreLog.Brief))
        {
            CoreLog.Verbose(
                $"OperationResponse.As (one in 2 s, D-147): returns {Status} as {typeof(TOther).Name} " +
                $"(reason={Reason})");
        }

        return new OperationResponse<TOther>(Status, default, Reason);
    }

    public override string ToString()
    {
        // the fields themselves, never CoreLog.Shown(this): Shown calls ToString and would loop
        if (CoreLog.Due("OperationResponse.ToString", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.ToString (one in 2 s, D-147): status={Status}, reason={Reason}");
        }

        return Reason.Length == 0 ? Status.ToString() : $"{Status}: {Reason}";
    }

    /// Same fields, same value (S3898: no boxing when a caller compares two of them). Expected outcome: true when every
    /// field is equal.
    public bool Equals(OperationResponse<T> other)
    {
        bool same = (Status, Value, Reason).Equals((other.Status, other.Value, other.Reason));
        if (CoreLog.Due("OperationResponse.Equals", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.Equals (one in 2 s, D-147): returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is OperationResponse<T> other && Equals(other);
        if (CoreLog.Due("OperationResponse.Equals(object)", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.Equals(object) (one in 2 s, D-147): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (Status, Value, Reason).GetHashCode();
        if (CoreLog.Due("OperationResponse.GetHashCode", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.GetHashCode (one in 2 s, D-147): returns {hash}");
        }

        return hash;
    }

    public static bool operator ==(OperationResponse<T> left, OperationResponse<T> right)
    {
        bool same = left.Equals(right);
        if (CoreLog.Due("OperationResponse.operator==", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.operator== (one in 2 s, D-147): returns {same}");
        }

        return same;
    }

    public static bool operator !=(OperationResponse<T> left, OperationResponse<T> right)
    {
        bool differ = !left.Equals(right);
        if (CoreLog.Due("OperationResponse.operator!=", CoreLog.Brief))
        {
            CoreLog.Verbose($"OperationResponse.operator!= (one in 2 s, D-147): returns {differ}");
        }

        return differ;
    }
}
