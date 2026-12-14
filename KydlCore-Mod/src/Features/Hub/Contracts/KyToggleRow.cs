// KyToggleRow.cs - A switch (made by )

using System;
using KydlCore.Common;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A switch (made by <see cref="KySection.Toggle" />).</summary>
public sealed class KyToggleRow : KyRow
{
    internal KyToggleRow(string label, bool on, Action<bool> changed) : base(label)
    {
        ModLog.Every("KyToggleRow.KyToggleRow:9", 2d, "KyToggleRow.KyToggleRow");
        On = on;
        Changed = changed;
    }

    /// <summary>Shown as on.</summary>
    public bool On { get; private set; }

    /// <summary>Called with the new state.</summary>
    public Action<bool> Changed { get; private set; }
}
