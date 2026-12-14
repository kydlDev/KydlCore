// KyNoteRow.cs - Explaining text (made by )

using KydlCore.Common;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>Explaining text (made by <see cref="KySection.Note" />).</summary>
public sealed class KyNoteRow : KyRow
{
    internal KyNoteRow(string text) : base(text)
    {
        ModLog.Every("KyNoteRow.KyNoteRow:7", 2d, "KyNoteRow.KyNoteRow");
    }
}
