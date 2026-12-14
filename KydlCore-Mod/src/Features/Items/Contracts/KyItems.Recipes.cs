// KyItems.Recipes.cs - The recipe of a contribution changed (KyRecipeConfig): the game's recipe is updated

using KydlCore.Common;

namespace KydlCore.Features.Items.Contracts;

public static partial class KyItems
{
    /// <summary>
    ///     The recipe of a contribution changed (KyRecipeConfig): the game's recipe is updated. Expected outcome: true when
    ///     it was.
    /// </summary>
    internal static bool RefreshRecipe(KyContribution contribution)
    {
        bool updated = contribution != null && Game.RefreshRecipe(contribution, contribution.Id);
        ModLog.Verbose($"KyItems.RefreshRecipe: '{(contribution == null ? "<none>" : contribution.Id)}' -> {updated}");
        return updated;
    }
}
