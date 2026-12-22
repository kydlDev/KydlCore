// KyTextRow.cs - A text box (made by )

using System;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>A text box (made by <see cref="KySection.TextBox" />).</summary>
public sealed class KyTextRow : KyRow
{
    private const int MaxLength64 = 64;

    internal KyTextRow(string label, string value, int maxLength, Action<string> changed) : base(label)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyTextRow.KyTextRow:9", CoreLog.Brief, "KyTextRow.KyTextRow");
        }

        Value = value ?? "";
        MaxLength = maxLength < 1 ? MaxLength64 : maxLength;
        Changed = changed;
    }

    /// <summary>The text shown.</summary>
    public string Value { get; private set; }

    /// <summary>Longest text the box takes.</summary>
    public int MaxLength { get; private set; }

    /// <summary>Called with the new text.</summary>
    public Action<string> Changed { get; private set; }
}
