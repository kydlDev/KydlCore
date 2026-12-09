using System;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A button (made by <see cref="KySection.Button" />).</summary>
public sealed class KyButtonRow : KyRow
{
    internal KyButtonRow(string label, Action clicked) : base(label)
    {
        Clicked = clicked;
    }

    /// <summary>Called when it is pressed.</summary>
    public Action Clicked { get; private set; }
}
