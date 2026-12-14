using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using KydlCore.Core;
using KydlCore.Features.Items.Contracts;

namespace KydlCore.Features.Items.Domain;

/// <summary>
///     The text form of a recipe's ingredients in a config file (KydlCore 1.3.0): <c>Wood:10, Stone:5, Flint:2:1</c> -
///     item, how many one craft takes and, optionally, how many more each quality level takes. Pure: tested in tests/Unit.
/// </summary>
internal static class KyRecipeTextRules
{
    /// <summary>
    ///     Reads the text. A part that is not <c>Item:number</c> is skipped (and counted in <paramref name="skipped" />).
    ///     Expected outcome: the ingredients in the order of the text (an empty array for empty text).
    /// </summary>
    internal static KyResource[] Parse(string text, out int skipped)
    {
        var list = new List<KyResource>();
        skipped = 0;
        foreach (string part in (text ?? "").Split(','))
        {
            if (part.Trim().Length == 0)
            {
                continue;
            }

            KyResource resource = ParsePart(part);
            if (resource == null)
            {
                skipped++;
            }
            else
            {
                list.Add(resource);
            }
        }

        if (CoreLog.On)
        {
            CoreLog.Verbose($"KyRecipeTextRules.Parse: '{text}' -> {list.Count} ingredient(s), {skipped} skipped");
        }

        return list.ToArray();
    }

    /// <summary>Expected outcome: the text of the ingredients, readable again by <see cref="Parse" />.</summary>
    internal static string Format(KyResource[] resources)
    {
        var builder = new StringBuilder();
        foreach (KyResource resource in resources ?? new KyResource[0])
        {
            if (resource == null || string.IsNullOrEmpty(resource.Item))
            {
                continue;
            }

            builder.Append(builder.Length == 0 ? "" : ", ").Append(resource.Item).Append(':').Append(resource.Amount);
            if (resource.AmountPerLevel != 0)
            {
                builder.Append(':').Append(resource.AmountPerLevel);
            }
        }

        string text = builder.ToString();
        if (CoreLog.On)
        {
            CoreLog.Verbose($"KyRecipeTextRules.Format: {(resources == null ? 0 : resources.Length)} ingredient(s) -> '{text}'");
        }

        return text;
    }

    private static KyResource ParsePart(string part)
    {
        string[] pieces = part.Split(':');
        KyResource resource = null;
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
                resource = new KyResource(pieces[0].Trim(), amount) { AmountPerLevel = perLevel };
            }
        }

        if (CoreLog.On)
        {
            CoreLog.Verbose($"KyRecipeTextRules.ParsePart: '{part}' -> {(resource == null ? "<skipped>" : resource.Item)}");
        }

        return resource;
    }
}
