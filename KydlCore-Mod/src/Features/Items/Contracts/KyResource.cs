// KyResource.cs - One resource of a recipe

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Items.Contracts;

/// <summary>One resource of a recipe.</summary>
public sealed class KyResource
{
    /// <summary>An empty resource; set the fields.</summary>
    public KyResource()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyResource.KyResource:20", CoreLog.Brief, "KyResource.KyResource");
        }
    }

    /// <summary>A resource of <paramref name="amount" /> x <paramref name="item" /> (a null item becomes "").</summary>
    public KyResource(string item, int amount)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyResource.KyResource:25", CoreLog.Brief, "KyResource.KyResource");
        }

        Item = item ?? "";
        Amount = amount;
    }

    /// <summary>How many one craft takes.</summary>
    public int Amount { get; set; } = 1;

    /// <summary>How many more each item quality level takes (items with upgrades).</summary>
    public int AmountPerLevel { get; set; }

    /// <summary>The ingredient's item prefab name ("Wood").</summary>
    public string Item { get; set; } = "";

    /// <summary>True = deconstructing the piece gives the ingredient back.</summary>
    public bool Recover { get; set; } = true;
}
