// KyColumnsRow.cs - The header of the value columns (made by )

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>The header of the value columns (made by <see cref="KySection.Columns" />).</summary>
public sealed class KyColumnsRow : KyRow
{
    internal KyColumnsRow(string value, string maxValue) : base("")
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyColumnsRow.KyColumnsRow:7", CoreLog.Brief, "KyColumnsRow.KyColumnsRow");
        }

        Value = value ?? "";
        MaxValue = maxValue ?? "";
    }

    /// <summary>The header over the value column.</summary>
    public string Value { get; private set; }

    /// <summary>The header over the max-quality column.</summary>
    public string MaxValue { get; private set; }
}
