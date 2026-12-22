// KyCell.cs - One cell of a table row

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>
///     One cell of a table row. Made with <see cref="Text" />, <see cref="Button" /> or <see cref="Drop" />.
/// </summary>
public sealed class KyCell
{
    internal Kinds Kind;

    private KyCell()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyCell.KyCell:16", CoreLog.Brief, "KyCell.KyCell");
        }

        Text = string.Empty;
        ConfirmText = string.Empty;
        YesText = string.Empty;
        NoText = string.Empty;
        Selected = string.Empty;
    }

    /// <summary>True when the text may hold rich-text tags (colours, emoji) - e.g. a player-styled name.</summary>
    public bool IsRich { get; private set; }

    /// <summary>The text (or the button label).</summary>
    public string Text { get; private set; }

    /// <summary>Called when the button is pressed (after the confirmation, if there is one).</summary>
    public Action Clicked { get; private set; }

    /// <summary>The question asked in the cell before a button acts ("" = acts at once).</summary>
    public string ConfirmText { get; private set; }

    /// <summary>The label of the confirming button.</summary>
    public string YesText { get; private set; }

    /// <summary>The label of the button that takes it back.</summary>
    public string NoText { get; private set; }

    /// <summary>The drop-down entries.</summary>
    public IList<KyChoice> Choices { get; private set; }

    /// <summary>The id shown as picked in a drop-down.</summary>
    public string Selected { get; private set; }

    /// <summary>Called with the picked id.</summary>
    public Action<string> Chosen { get; private set; }

    /// <summary>A text cell.</summary>
    public static KyCell Label(string text)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyCell.Label:54", CoreLog.Brief, "KyCell.Label returns");
        }

        return new KyCell { Kind = Kinds.Text, Text = text ?? "" };
    }

    /// <summary>A text cell that shows rich-text tags (a player-styled name).</summary>
    public static KyCell Rich(string text)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyCell.Rich:60", CoreLog.Brief, "KyCell.Rich returns");
        }

        return new KyCell { Kind = Kinds.Text, Text = text ?? "", IsRich = true };
    }

    /// <summary>A button cell.</summary>
    public static KyCell Button(string label, Action clicked)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyCell.Button:66", CoreLog.Brief, "KyCell.Button returns");
        }

        return new KyCell { Kind = Kinds.Button, Text = label ?? "", Clicked = clicked };
    }

    /// <summary>A drop-down cell.</summary>
    public static KyCell Drop(IList<KyChoice> choices, string selected, Action<string> chosen)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KyCell.Drop(choices={CoreLog.Shown(choices)}, selected={CoreLog.Shown(selected)}, " +
                $"chosen={CoreLog.Shown(chosen)})");
        }

        {
            var dropResult = new KyCell
            {
                Kind = Kinds.Drop,
                Choices = choices ?? new List<KyChoice>(),
                Selected = selected ?? "",
                Chosen = chosen
            };
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KyCell.Drop: returns {CoreLog.Shown(dropResult)} (line 237)");
            }

            return dropResult;
        }
    }

    /// <summary>
    ///     Makes this button ask `question` with Yes / No buttons in its place before it acts. Returns the cell.
    /// </summary>
    public KyCell Confirm(string question, string yes, string no)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KyCell.Confirm(question={CoreLog.Shown(question)}, yes={CoreLog.Shown(yes)}, " +
                $"no={CoreLog.Shown(no)})");
        }

        ConfirmText = question ?? "";
        YesText = yes ?? "";
        NoText = no ?? "";
        {
            KyCell confirm = this;
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KyCell.Confirm: returns {CoreLog.Shown(confirm)} (line 245)");
            }

            return confirm;
        }
    }

    internal enum Kinds
    {
        Text,
        Button,
        Drop
    }
}
