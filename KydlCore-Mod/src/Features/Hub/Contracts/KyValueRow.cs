// KyValueRow.cs - Label and value (made by )

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>Label and value (made by <see cref="KySection.Value" />).</summary>
public sealed class KyValueRow : KyRow
{
    private const string LogKyValueRowKyValueRow7 = "KyValueRow.KyValueRow:7";
    private const string LogKyValueRowKyValueRow = "KyValueRow.KyValueRow";

    internal KyValueRow(string label, string value, string maxValue) : base(label)
    {
        ModLog.Every(LogKyValueRowKyValueRow7, CoreLog.Brief, LogKyValueRowKyValueRow);
        Value = value ?? "";
        MaxValue = maxValue ?? "";
    }

    /// <summary>The value.</summary>
    public string Value { get; private set; }

    /// <summary>The value at max quality ("" = the value does not change with quality).</summary>
    public string MaxValue { get; private set; }
}
