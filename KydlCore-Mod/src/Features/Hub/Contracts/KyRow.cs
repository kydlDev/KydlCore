// KyRow.cs - One row of a

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>One row of a <see cref="KySection" />.</summary>
public abstract class KyRow
{
    private protected KyRow(string label)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyRow.KyRow:7", CoreLog.Brief, "KyRow.KyRow");
        }

        Label = label ?? "";
    }

    /// <summary>The label (the text for a note).</summary>
    public string Label { get; private set; }
}
