// KyChoice.cs - One entry of a drop-down

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>One entry of a drop-down.</summary>
public sealed class KyChoice
{
    /// <summary>Makes a choice.</summary>
    public KyChoice(string id, string text)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyChoice.KyChoice:8", CoreLog.Brief, "KyChoice.KyChoice");
        }

        Id = id ?? "";
        Text = text ?? "";
    }

    /// <summary>What the mod identifies it by.</summary>
    public string Id { get; private set; }

    /// <summary>What the player reads.</summary>
    public string Text { get; private set; }
}
