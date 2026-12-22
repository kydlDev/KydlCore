// KyRecipeTextRules.cs - One ingredient as the text form holds it: the item, how many one craft takes, how many more
// per quality level

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using KydlCore.Core;

namespace KydlCore.Features.Items.Domain;

/// <summary>
///     One ingredient as the text form holds it: the item, how many one craft takes, how many more per quality level.
/// </summary>
internal readonly struct RecipeIngredient : IEquatable<RecipeIngredient>
{
    internal RecipeIngredient(string item, int amount, int amountPerLevel)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"RecipeIngredient: {item} x{amount} (+{amountPerLevel} per level)");
        }

        Item = item;
        Amount = amount;
        AmountPerLevel = amountPerLevel;
    }

    internal string Item { get; }
    internal int Amount { get; }
    internal int AmountPerLevel { get; }

    /// <summary>Value equality (S3898).</summary>
    bool IEquatable<RecipeIngredient>.Equals(RecipeIngredient other)
    {
        return Equals(Item, other.Item) && Amount == other.Amount && AmountPerLevel == other.AmountPerLevel;
    }

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("RecipeIngredient.Equals", CoreLog.Brief, "RecipeIngredient.Equals()");
        }

        bool result = obj is RecipeIngredient other && ((IEquatable<RecipeIngredient>)this).Equals(other);

        if (CoreLog.IsOn())
        {
            CoreLog.Every("RecipeIngredient.Equals:returns", CoreLog.Brief,
                $"RecipeIngredient.Equals: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("RecipeIngredient.GetHashCode", CoreLog.Brief, "RecipeIngredient.GetHashCode()");
        }

        int result = unchecked(((Item?.GetHashCode() ?? 0) * 397) ^ (Amount.GetHashCode() * 397) ^
                               AmountPerLevel.GetHashCode());

        if (CoreLog.IsOn())
        {
            CoreLog.Every("RecipeIngredient.GetHashCode:returns", CoreLog.Brief,
                $"RecipeIngredient.GetHashCode: returns {CoreLog.Shown(result)}");
        }

        return result;
    }
}

/// <summary>
///     The text form of a recipe's ingredients in a config file (KydlCore 1.3.0): <c>Wood:10, Stone:5, Flint:2:1</c> -
///     item, how many one craft takes and, optionally, how many more each quality level takes. Pure: tested in
///     tests/Unit.
/// </summary>
internal static class KyRecipeTextRules
{
    /// <summary>
    ///     Reads the text. A part that is not <c>Item:number</c> is skipped (and counted in
    ///     <paramref name="skipped" />). Expected outcome: the ingredients in the order of the text (an empty array for
    ///     empty text).
    /// </summary>
    internal static RecipeIngredient[] Parse(string text, out int skipped)
    {
        var list = new List<RecipeIngredient>();
        skipped = 0;
        foreach (string part in (text ?? "").Split(','))
        {
            if (part.Trim().Length == 0)
            {
                continue;
            }

            if (TryParsePart(part, out RecipeIngredient ingredient))
            {
                list.Add(ingredient);
            }
            else
            {
                skipped++;
            }
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyRecipeTextRules.Parse: '{text}' -> {list.Count} ingredient(s), {skipped} skipped");
        }

        return list.ToArray();
    }

    /// <summary>Expected outcome: the text of the ingredients, readable again by <see cref="Parse" />.</summary>
    internal static string Format(IEnumerable<RecipeIngredient> ingredients)
    {
        var builder = new StringBuilder();
        foreach (RecipeIngredient ingredient in ingredients ?? new RecipeIngredient[0])
        {
            if (string.IsNullOrEmpty(ingredient.Item))
            {
                continue;
            }

            builder.Append(builder.Length == 0 ? "" : ", ").Append(ingredient.Item).Append(':')
                .Append(ingredient.Amount);
            if (ingredient.AmountPerLevel != 0)
            {
                builder.Append(':').Append(ingredient.AmountPerLevel);
            }
        }

        string text = builder.ToString();
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyRecipeTextRules.Format: -> '{text}'");
        }

        return text;
    }

    private static bool TryParsePart(string part, out RecipeIngredient ingredient)
    {
        string[] pieces = part.Split(':');
        bool ok = false;
        ingredient = default;
        bool shaped = pieces.Length >= 2 && pieces.Length <= 3 && pieces[0].Trim().Length > 0;
        if (shaped && int.TryParse(pieces[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int amount)
                   && amount > 0)
        {
            int perLevel = 0;
            bool levelOk = pieces.Length == 2 ||
                           int.TryParse(pieces[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture,
                               out perLevel);
            if (levelOk)
            {
                ingredient = new RecipeIngredient(pieces[0].Trim(), amount, perLevel);
                ok = true;
            }
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyRecipeTextRules.TryParsePart: '{part}' -> {(ok ? ingredient.Item : "<skipped>")}");
        }

        return ok;
    }
}
