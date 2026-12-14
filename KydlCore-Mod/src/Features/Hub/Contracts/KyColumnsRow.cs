// KyColumnsRow.cs - The header of the value columns (made by )

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>The header of the value columns (made by <see cref="KySection.Columns" />).</summary>
public sealed class KyColumnsRow : KyRow
{
    private const string LogKyColumnsRowKyColumnsRow7 = "KyColumnsRow.KyColumnsRow:7";
    private const string LogKyColumnsRowKyColumnsRow = "KyColumnsRow.KyColumnsRow";

    internal KyColumnsRow(string value, string maxValue) : base("")
    {
        ModLog.Every(LogKyColumnsRowKyColumnsRow7, CoreLog.Brief, LogKyColumnsRowKyColumnsRow);
        Value = value ?? "";
        MaxValue = maxValue ?? "";
    }

    /// <summary>The header over the value column.</summary>
    public string Value { get; private set; }

    /// <summary>The header over the max-quality column.</summary>
    public string MaxValue { get; private set; }
}
