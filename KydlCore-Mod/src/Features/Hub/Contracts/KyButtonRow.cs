// KyButtonRow.cs - A button (made by )

using System;
using KydlCore.Common;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A button (made by <see cref="KySection.Button" />).</summary>
public sealed class KyButtonRow : KyRow
{
    internal KyButtonRow(string label, Action clicked) : base(label)
    {
        ModLog.Every("KyButtonRow.KyButtonRow:9", 2d, "KyButtonRow.KyButtonRow");
        Clicked = clicked;
    }

    /// <summary>Called when it is pressed.</summary>
    public Action Clicked { get; private set; }
}
