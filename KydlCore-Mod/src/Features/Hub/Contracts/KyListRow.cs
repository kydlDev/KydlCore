// KyListRow.cs - A list of lines (made by )

using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A list of lines (made by <see cref="KySection.List" />).</summary>
public sealed class KyListRow : KyRow
{
    internal KyListRow(string title, IList<string> items) : base(title)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyListRow.KyListRow:9", CoreLog.Brief, "KyListRow.KyListRow");
        }

        Items = items ?? new List<string>();
    }

    /// <summary>The lines.</summary>
    public IList<string> Items { get; private set; }
}
