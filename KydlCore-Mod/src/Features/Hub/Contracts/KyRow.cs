// KyRow.cs - One row of a 

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>One row of a <see cref="KySection" />.</summary>
public abstract class KyRow
{
    private const string LogKyRowKyRow7 = "KyRow.KyRow:7";
    private const string LogKyRowKyRow = "KyRow.KyRow";

    private protected KyRow(string label)
    {
        ModLog.Every(LogKyRowKyRow7, CoreLog.Brief, LogKyRowKyRow);
        Label = label ?? "";
    }

    /// <summary>The label (the text for a note).</summary>
    public string Label { get; private set; }
}
