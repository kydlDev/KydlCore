using System.Collections.Generic;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A list of lines (made by <see cref="KySection.List" />).</summary>
public sealed class KyListRow : KyRow
{
    internal KyListRow(string title, IList<string> items) : base(title)
    {
        Items = items ?? new List<string>();
    }

    /// <summary>The lines.</summary>
    public IList<string> Items { get; private set; }
}
