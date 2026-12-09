using System;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A switch (made by <see cref="KySection.Toggle" />).</summary>
public sealed class KyToggleRow : KyRow
{
    internal KyToggleRow(string label, bool on, Action<bool> changed) : base(label)
    {
        On = on;
        Changed = changed;
    }

    /// <summary>Shown as on.</summary>
    public bool On { get; private set; }

    /// <summary>Called with the new state.</summary>
    public Action<bool> Changed { get; private set; }
}
