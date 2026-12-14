// KyResult.cs - The answer of : accepted (with the normalised id) or rejected with the reason

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Items.Contracts;

/// <summary>
///     The answer of <see cref="KyItems.Contribute" />: accepted (with the normalised id) or rejected with the reason.
/// </summary>
public sealed class KyResult
{
    private const string LogKyResultKyResult11 = "KyResult.KyResult:11";
    private const string LogKyResultKyResult = "KyResult.KyResult";
    private const string LogKyResultOk23 = "KyResult.Ok:23";
    private const string LogKyResultOkReturns = "KyResult.Ok returns";
    private const string LogKyResultRejected28 = "KyResult.Rejected:28";
    private const string LogKyResultRejectedReturns = "KyResult.Rejected returns";
    private const string LogKyResultToString34 = "KyResult.ToString:34";
    private const string LogKyResultToStringReturns = "KyResult.ToString returns";

    private KyResult()
    {
        ModLog.Every(LogKyResultKyResult11, CoreLog.Brief, LogKyResultKyResult);
    }

    /// <summary>True when the contribution was taken into the registry.</summary>
    public bool Accepted { get; private set; }

    /// <summary>The normalised id ("&lt;modid&gt;:&lt;item&gt;").</summary>
    public string Id { get; private set; }

    /// <summary>Why it was rejected, or a note on an accepted one ("" when there is none).</summary>
    public string Reason { get; private set; }

    internal static KyResult Ok(string id, string reason = "")
    {
        ModLog.Every(LogKyResultOk23, CoreLog.Brief, LogKyResultOkReturns);
        return new KyResult { Accepted = true, Id = id ?? "", Reason = reason ?? "" };
    }

    internal static KyResult Rejected(string id, string reason)
    {
        ModLog.Every(LogKyResultRejected28, CoreLog.Brief, LogKyResultRejectedReturns);
        return new KyResult { Accepted = false, Id = id ?? "", Reason = reason ?? "" };
    }

    /// <summary>"accepted &lt;id&gt;" / "rejected &lt;id&gt;: &lt;reason&gt;".</summary>
    public override string ToString()
    {
        ModLog.Every(LogKyResultToString34, CoreLog.Brief, LogKyResultToStringReturns);
        return (Accepted ? "accepted " : "rejected ") + Id + (string.IsNullOrEmpty(Reason) ? "" : $": {Reason}");
    }
}
