// KyListRow.cs - A list of lines (made by )

using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A list of lines (made by <see cref="KySection.List" />).</summary>
public sealed class KyListRow : KyRow
{
    private const string LogKyListRowKyListRow9 = "KyListRow.KyListRow:9";
    private const string LogKyListRowKyListRow = "KyListRow.KyListRow";

    internal KyListRow(string title, IList<string> items) : base(title)
    {
        ModLog.Every(LogKyListRowKyListRow9, CoreLog.Brief, LogKyListRowKyListRow);
        Items = items ?? new List<string>();
    }

    /// <summary>The lines.</summary>
    public IList<string> Items { get; private set; }
}
