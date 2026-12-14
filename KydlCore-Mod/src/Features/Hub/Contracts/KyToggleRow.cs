// KyToggleRow.cs - A switch (made by )

using System;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A switch (made by <see cref="KySection.Toggle" />).</summary>
public sealed class KyToggleRow : KyRow
{
    private const string LogKyToggleRowKyToggleRow9 = "KyToggleRow.KyToggleRow:9";
    private const string LogKyToggleRowKyToggleRow = "KyToggleRow.KyToggleRow";

    internal KyToggleRow(string label, bool on, Action<bool> changed) : base(label)
    {
        ModLog.Every(LogKyToggleRowKyToggleRow9, CoreLog.Brief, LogKyToggleRowKyToggleRow);
        On = on;
        Changed = changed;
    }

    /// <summary>Shown as on.</summary>
    public bool On { get; private set; }

    /// <summary>Called with the new state.</summary>
    public Action<bool> Changed { get; private set; }
}
