// KyResource.cs - One resource of a recipe

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Items.Contracts;

/// <summary>One resource of a recipe.</summary>
public sealed class KyResource
{
    private const string LogKyResourceKyResource20 = "KyResource.KyResource:20";
    private const string LogKyResourceKyResource = "KyResource.KyResource";
    private const string LogKyResourceKyResource25 = "KyResource.KyResource:25";

    /// <summary>How many one craft takes.</summary>
    public int Amount = 1;

    /// <summary>How many more each item quality level takes (items with upgrades).</summary>
    public int AmountPerLevel;

    /// <summary>The ingredient's item prefab name ("Wood").</summary>
    public string Item = "";

    /// <summary>True = deconstructing the piece gives the ingredient back.</summary>
    public bool Recover = true;

    /// <summary>An empty resource; set the fields.</summary>
    public KyResource()
    {
        ModLog.Every(LogKyResourceKyResource20, CoreLog.Brief, LogKyResourceKyResource);
    }

    /// <summary>A resource of <paramref name="amount" /> x <paramref name="item" /> (a null item becomes "").</summary>
    public KyResource(string item, int amount)
    {
        ModLog.Every(LogKyResourceKyResource25, CoreLog.Brief, LogKyResourceKyResource);
        Item = item ?? "";
        Amount = amount;
    }
}
