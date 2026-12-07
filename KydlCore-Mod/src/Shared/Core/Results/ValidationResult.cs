// ValidationResult.cs - the answer of one validation step of a pipeline.

namespace KydlCore.Core;

/// <summary>
///     Kydl.Core (Architecture V2, SteveTheTroll D-169): the answer of one validation step of a pipeline. Valid lets
///     the pipeline go on; otherwise it stops with Rejected (a rule refused) or Ignored (does not apply now). Readonly
///     struct: no allocation per check.
/// </summary>
public readonly struct ValidationResult
{
    /// Success = valid; Rejected / Ignored = the pipeline stops with this status.
    public ResponseStatus Status { get; }

    public string Reason { get; }

    private ValidationResult(ResponseStatus status, string reason)
    {
        if (CoreLog.Due("ValidationResult.ValidationResult", 2d))
        {
            CoreLog.Verbose($"ValidationResult.ValidationResult (one in 2 s, D-147)(status={status}, reason={reason})");
        }

        Status = status;
        Reason = reason ?? "";
    }

    public bool IsValid => Status == ResponseStatus.Success;

    public static readonly ValidationResult Valid = new(ResponseStatus.Success, "");

    public static ValidationResult Reject(string reason)
    {
        if (CoreLog.Due("ValidationResult.Reject", 2d))
        {
            CoreLog.Verbose($"ValidationResult.Reject (one in 2 s, D-147): returns Rejected(reason={reason})");
        }

        return new ValidationResult(ResponseStatus.Rejected, reason);
    }

    public static ValidationResult Ignore(string reason)
    {
        if (CoreLog.Due("ValidationResult.Ignore", 2d))
        {
            CoreLog.Verbose($"ValidationResult.Ignore (one in 2 s, D-147): returns Ignored(reason={reason})");
        }

        return new ValidationResult(ResponseStatus.Ignored, reason);
    }

    /// Valid when `condition` holds, else Rejected with `reason` (no allocation when the reason is a constant).
    public static ValidationResult RejectUnless(bool condition, string reason)
    {
        if (CoreLog.Due("ValidationResult.RejectUnless", 2d))
        {
            CoreLog.Verbose(
                $"ValidationResult.RejectUnless (one in 2 s, D-147): condition={condition} -> " +
                    $"{(condition ? "Valid" : "Rejected")} (reason={reason})");
        }

        return condition ? Valid : Reject(reason);
    }

    /// Valid when `condition` holds, else Ignored with `reason`.
    public static ValidationResult IgnoreUnless(bool condition, string reason)
    {
        if (CoreLog.Due("ValidationResult.IgnoreUnless", 2d))
        {
            CoreLog.Verbose(
                $"ValidationResult.IgnoreUnless (one in 2 s, D-147): condition={condition} -> " +
                    $"{(condition ? "Valid" : "Ignored")} (reason={reason})");
        }

        return condition ? Valid : Ignore(reason);
    }

    public override string ToString()
    {
        // the fields themselves, never CoreLog.Shown(this): Shown calls ToString and would loop
        if (CoreLog.Due("ValidationResult.ToString", 2d))
        {
            CoreLog.Verbose($"ValidationResult.ToString (one in 2 s, D-147): status={Status}, reason={Reason}");
        }

        return IsValid ? "Valid" : $"{Status}: {Reason}";
    }
}
