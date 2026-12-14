// KyHostedRow.cs - An element the mod builds (made by )

using System;
using KydlCore.Common;
using UnityEngine.UIElements;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>An element the mod builds (made by <see cref="KySection.Hosted" />).</summary>
public sealed class KyHostedRow : KyRow
{
    private const string LogKyHostedRowKyHostedRow10 = "KyHostedRow.KyHostedRow:10";
    private const string LogKyHostedRowKyHostedRow = "KyHostedRow.KyHostedRow";

    internal KyHostedRow(Func<VisualElement> build) : base("")
    {
        ModLog.Every(LogKyHostedRowKyHostedRow10, CoreLog.Brief, LogKyHostedRowKyHostedRow);
        Build = build;
    }

    /// <summary>Builds the element.</summary>
    public Func<VisualElement> Build { get; private set; }
}
