// KyButtonRow.cs - A button (made by )

using System;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A button (made by <see cref="KySection.Button" />).</summary>
public sealed class KyButtonRow : KyRow
{
    private const string LogKyButtonRowKyButtonRow9 = "KyButtonRow.KyButtonRow:9";
    private const string LogKyButtonRowKyButtonRow = "KyButtonRow.KyButtonRow";

    internal KyButtonRow(string label, Action clicked) : base(label)
    {
        ModLog.Every(LogKyButtonRowKyButtonRow9, CoreLog.Brief, LogKyButtonRowKyButtonRow);
        Clicked = clicked;
    }

    /// <summary>Called when it is pressed.</summary>
    public Action Clicked { get; private set; }
}
