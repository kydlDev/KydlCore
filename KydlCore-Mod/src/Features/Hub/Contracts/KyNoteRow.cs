// KyNoteRow.cs - Explaining text (made by )

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>Explaining text (made by <see cref="KySection.Note" />).</summary>
public sealed class KyNoteRow : KyRow
{
    private const string LogKyNoteRowKyNoteRow7 = "KyNoteRow.KyNoteRow:7";
    private const string LogKyNoteRowKyNoteRow = "KyNoteRow.KyNoteRow";

    internal KyNoteRow(string text) : base(text)
    {
        ModLog.Every(LogKyNoteRowKyNoteRow7, CoreLog.Brief, LogKyNoteRowKyNoteRow);
    }
}
