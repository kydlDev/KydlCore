// KyValueRow.cs - Label and value (made by )

using KydlCore.Common;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>Label and value (made by <see cref="KySection.Value" />).</summary>
public sealed class KyValueRow : KyRow
{
    internal KyValueRow(string label, string value, string maxValue) : base(label)
    {
        ModLog.Every("KyValueRow.KyValueRow:7", 2d, "KyValueRow.KyValueRow");
        Value = value ?? "";
        MaxValue = maxValue ?? "";
    }

    /// <summary>The value.</summary>
    public string Value { get; private set; }

    /// <summary>The value at max quality ("" = the value does not change with quality).</summary>
    public string MaxValue { get; private set; }
}
