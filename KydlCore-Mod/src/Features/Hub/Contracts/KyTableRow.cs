// KyTableRow.cs - A table (made by )

using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A table (made by <see cref="KySection.Table" />).</summary>
public sealed class KyTableRow : KyRow
{
    internal KyTableRow(IList<string> headers, IList<IList<KyCell>> cells) : base("")
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyTableRow.KyTableRow(headers={CoreLog.Shown(headers)})");
        }

        Headers = headers ?? new List<string>();
        Cells = cells ?? new List<IList<KyCell>>();
    }

    /// <summary>The header texts.</summary>
    public IList<string> Headers { get; private set; }

    /// <summary>The rows of cells.</summary>
    public IList<IList<KyCell>> Cells { get; private set; }
}
