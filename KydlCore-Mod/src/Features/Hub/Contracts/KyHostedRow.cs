using System;
using UnityEngine.UIElements;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>An element the mod builds (made by <see cref="KySection.Hosted" />).</summary>
public sealed class KyHostedRow : KyRow
{
    internal KyHostedRow(Func<VisualElement> build) : base("")
    {
        Build = build;
    }

    /// <summary>Builds the element.</summary>
    public Func<VisualElement> Build { get; private set; }
}
