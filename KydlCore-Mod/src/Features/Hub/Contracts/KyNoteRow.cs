// KyNoteRow.cs - Explaining text (made by )

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>Explaining text (made by <see cref="KySection.Note" />).</summary>
public sealed class KyNoteRow : KyRow
{
    internal KyNoteRow(string text) : base(text)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyNoteRow.KyNoteRow:7", CoreLog.Brief, "KyNoteRow.KyNoteRow");
        }
    }
}
