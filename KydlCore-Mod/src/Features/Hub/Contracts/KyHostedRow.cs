// KyHostedRow.cs - An element the mod builds (made by )

using System;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine.UIElements;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>An element the mod builds (made by <see cref="KySection.Hosted" />).</summary>
public sealed class KyHostedRow : KyRow
{
    internal KyHostedRow(Func<VisualElement> build) : base("")
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyHostedRow.KyHostedRow:10", CoreLog.Brief, "KyHostedRow.KyHostedRow");
        }

        Build = build;
    }

    /// <summary>Builds the element.</summary>
    public Func<VisualElement> Build { get; private set; }
}
