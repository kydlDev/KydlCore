namespace KydlCore.Features.Hub.Contracts;

/// <summary>One row of a <see cref="KySection" />.</summary>
public abstract class KyRow
{
    private protected KyRow(string label)
    {
        Label = label ?? "";
    }

    /// <summary>The label (the text for a note).</summary>
    public string Label { get; private set; }
}
