// KySkillRules.cs - pure part of KySkills: the stable skill number of an identifier.

using System;
using System.Text.RegularExpressions;

namespace KydlCore.Core;

/// <summary>
///     The pure part of KySkills (unit-tested): the skill number of an identifier = the game's stable string hash (so
///     saved levels keep their skill).
/// </summary>
public static class KySkillRules
{
    private const int I2 = 2;
    private const int H15 = 5;
    private const int H25 = 5;
    private const int Times1566083941 = 1566083941;

    /// <summary>
    ///     Valheim's GetStableHashCode, copied (pure): same text, same number on every machine. Expected outcome: the
    ///     number (null is read as "").
    /// </summary>
    public static int TypeNumber(string identifier)
    {
        string text = identifier ?? "";
        int number;
        unchecked
        {
            int h1 = 5381, h2 = h1;
            for (int i = 0; i < text.Length && text[i] != '\0'; i += I2)
            {
                h1 = ((h1 << H15) + h1) ^ text[i];
                if (i == text.Length - 1 || text[i + 1] == '\0')
                {
                    break;
                }

                h2 = ((h2 << H25) + h2) ^ text[i + 1];
            }

            number = h1 + h2 * Times1566083941;
        }

        if (CoreLog.On)
        {
            CoreLog.Verbose($"KySkillRules.TypeNumber: '{identifier}' -> {number}");
        }

        return number;
    }

    /// <summary>
    ///     The game writes a skill's name as "$skill_" + the skill number, and its text lookup stops a word at the
    ///     minus sign: a NEGATIVE number (half of the hash numbers) leaves "$skill_" (unknown, shown as "[skill_]") and
    ///     a stray "-123". The safe spelling replaces the minus with an "n": "$skill_-5" -> "$skill_n5". Expected
    ///     outcome: the text with every "$skill_-digits" respelled (the same text when there is none).
    /// </summary>
    public static string SafeSkillText(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf("$skill_-", StringComparison.Ordinal) < 0)
        {
            if (CoreLog.On)
            {
                CoreLog.Verbose($"KySkillRules.SafeSkillText: unchanged '{text}'");
            }

            return text;
        }

        string fixedText = Regex.Replace(text, @"\$skill_-(\d)", "$$skill_n$1");
        if (CoreLog.On)
        {
            CoreLog.Verbose($"KySkillRules.SafeSkillText: '{text}' -> '{fixedText}'");
        }

        return fixedText;
    }

    /// <summary>
    ///     The translation key of a skill number: "skill_123", and "skill_n123" for a negative number (see
    ///     SafeSkillText).
    /// </summary>
    public static string TokenFor(int number)
    {
        string token = number < 0 ? "skill_n" + -(long)number : "skill_" + number;
        if (CoreLog.On)
        {
            CoreLog.Verbose($"KySkillRules.TokenFor: {number} -> '{token}'");
        }

        return token;
    }

    /// <summary>
    ///     The level a skill has after a death that takes <paramref name="lossPercent" /> percent of it. Expected
    ///     outcome: the new level, never below 0 (a loss outside 0-100 is cut to that range).
    /// </summary>
    public static float LevelAfterLoss(float level, int lossPercent)
    {
        int loss = lossPercent < 0 ? 0 : lossPercent > 100 ? 100 : lossPercent;
        float after = level - level * loss / 100f;
        after = after < 0f ? 0f : after;
        if (CoreLog.On)
        {
            CoreLog.Verbose($"KySkillRules.LevelAfterLoss: level {level} loss {lossPercent}% -> {after}");
        }

        return after;
    }
}
