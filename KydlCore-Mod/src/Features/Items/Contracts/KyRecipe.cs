// KyRecipe.cs - Recipe information of a contribution

namespace KydlCore.Features.Items.Contracts;

/// <summary>Recipe information of a contribution.</summary>
public sealed class KyRecipe
{
    /// <summary>How many one craft makes (items).</summary>
    public int Amount { get; set; } = 1;

    /// <summary>
    ///     Crafting station prefab name ("piece_workbench"); "" = crafted by hand (items) / no station (pieces).
    /// </summary>
    public string CraftingStation { get; set; } = "";

    /// <summary>The station level the recipe needs (1 = any level).</summary>
    public int MinStationLevel { get; set; } = 1;

    /// <summary>The ingredients (may be empty).</summary>
    public KyResource[] Resources { get; set; } = new KyResource[0];
}
