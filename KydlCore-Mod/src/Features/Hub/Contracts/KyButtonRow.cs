// KyButtonRow.cs - A button (made by )

using System;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A button (made by <see cref="KySection.Button" />).</summary>
public sealed class KyButtonRow : KyRow
{
    internal KyButtonRow(string label, Action clicked) : base(label)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyButtonRow.KyButtonRow:9", CoreLog.Brief, "KyButtonRow.KyButtonRow");
        }

        Clicked = clicked;
    }

    /// <summary>Called when it is pressed.</summary>
    public Action Clicked { get; private set; }
}
