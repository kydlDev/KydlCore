// KyStatusEffectRules.cs - pure part of KyStatusEffects: the translation keys of an effect's texts.

using System.Text;

namespace KydlCore.Core;

/// <summary>
///     The pure part of KyStatusEffects (unit-tested): the translation key of an effect's name and tooltip. Valheim
///     reads a key as <c>$word</c> where a word has letters, digits and underscores only.
/// </summary>
public static class KyStatusEffectRules
{
    private const int C128 = 128;

    /// <summary>
    ///     The key of one text of an effect: <c>kyse_&lt;effect&gt;_&lt;part&gt;</c> in lower case, every other
    ///     character an underscore. Expected outcome: that key (never empty).
    /// </summary>
    public static string TextKey(string effectName, string part)
    {
        var builder = new StringBuilder("kyse_");
        AppendWord(builder, effectName);
        builder.Append('_');
        AppendWord(builder, part);
        string key = builder.ToString();
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyStatusEffectRules.TextKey: '{effectName}' / '{part}' -> '{key}'");
        }

        return key;
    }

    private static void AppendWord(StringBuilder builder, string word)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyStatusEffectRules.AppendWord: adds '{word}'");
        }

        foreach (char c in word ?? "")
        {
            builder.Append(char.IsLetterOrDigit(c) && c < C128 ? char.ToLowerInvariant(c) : '_');
        }
    }
}
