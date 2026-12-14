// TranslationFile.Reader.cs - The reading and quoting side of the translation files (split from TranslationFile, class size)

using System.Collections.Generic;
using System.Globalization;
using System.Text;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>The reading and quoting side of the translation files (split from TranslationFile, class size).</summary>
internal static partial class TranslationFile
{
    /// <summary>
    ///     Reads <c>{ "key": "text", ... }</c> from <paramref name="i" /> on into <paramref name="table" />. Expected
    ///     outcome: null when the object is complete, else the problem (where it went wrong).
    /// </summary>
    private static string ReadObject(string s, ref int i, Dictionary<string, string> table)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadObject", 2d, $"TranslationFile.ReadObject(s={s}, i={i})");
        }

        Skip(s, ref i);
        string problem = i >= s.Length || s[i] != '{' ? "no '{' at the start" : null;
        bool more = problem == null;
        if (more)
        {
            i++;
            Skip(s, ref i);
            more = i >= s.Length || s[i] != '}';
        }

        problem = more ? ReadEntries(s, ref i, table) : problem;
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadObject:end", 2d, $"TranslationFile.ReadObject: returns {problem}");
        }

        return problem;
    }

    /// <summary>
    ///     The entries after the opening brace up to the closing one. Expected outcome: null when the closing brace is
    ///     there, else the problem.
    /// </summary>
    private static string ReadEntries(string s, ref int i, Dictionary<string, string> table)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadEntries", 2d, $"TranslationFile.ReadEntries(s={s}, i={i})");
        }

        string problem = "the object is not closed";
        bool going = true;
        while (going && i < s.Length)
        {
            problem = ReadEntry(s, ref i, table, out string key);
            Skip(s, ref i);
            bool comma = problem == null && i < s.Length && s[i] == ',';
            bool close = problem == null && i < s.Length && s[i] == '}';
            if (comma)
            {
                i++;
                Skip(s, ref i);
                problem = "the object is not closed";
            }
            else
            {
                problem = problem ?? (close ? null : "no ',' or '}' after \"" + key + "\"");
                going = false;
            }
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadEntries:end", 2d, $"TranslationFile.ReadEntries: returns {problem}");
        }

        return problem;
    }

    /// <summary>
    ///     One <c>"key": value</c> pair. A text value goes into the table, any other value is skipped. Expected
    ///     outcome: null when the pair is valid, else the problem.
    /// </summary>
    private static string ReadEntry(string s, ref int i, Dictionary<string, string> table, out string key)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadEntry", 2d, $"TranslationFile.ReadEntry(s={s}, i={i})");
        }

        string problem = null;
        if (!ReadString(s, ref i, out key))
        {
            problem = "a key is not a string near position " + i;
        }
        else
        {
            Skip(s, ref i);
            if (i >= s.Length || s[i] != ':')
            {
                problem = "no ':' after \"" + key + "\"";
            }
            else
            {
                i++;
                Skip(s, ref i);
                problem = ReadValue(s, ref i, key, table);
            }
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadEntry:end", 2d, $"TranslationFile.ReadEntry: returns {problem}");
        }

        return problem;
    }

    /// <summary>
    ///     The value of <paramref name="key" />: a text is stored, anything else skipped. Expected outcome: null when
    ///     the value is valid, else the problem.
    /// </summary>
    private static string ReadValue(string s, ref int i, string key, Dictionary<string, string> table)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadValue", 2d, $"TranslationFile.ReadValue(s={s}, i={i}, key={key})");
        }

        string problem = null;
        if (i < s.Length && s[i] == '"')
        {
            if (ReadString(s, ref i, out string value))
            {
                table[key] = value;
            }
            else
            {
                problem = "the text of \"" + key + "\" is not closed";
            }
        }
        else if (!SkipValue(s, ref i))
        {
            problem = "the value of \"" + key + "\" is not valid";
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadValue:end", 2d, $"TranslationFile.ReadValue: returns {problem}");
        }

        return problem;
    }

    private static string Quote(string s)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.Quote", 2d, $"TranslationFile.Quote(s={s})");
        }

        var sb = new StringBuilder("\"");
        foreach (char c in s)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20)
                    {
                        sb.Append("\\u").Append(((int)c).ToString("x4"));
                    }
                    else
                    {
                        sb.Append(c);
                    }

                    break;
            }
        }

        {
            string returnedAtQuote = sb.Append('"').ToString();
            if (CoreLog.On)
            {
                ModLog.Every("TranslationFile.Quote:end", 2d, $"TranslationFile.Quote: returns {returnedAtQuote}");
            }

            return returnedAtQuote;
        }
    }

    private static void Skip(string s, ref int i)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.Skip", 2d, $"TranslationFile.Skip(s={s}, i={i})");
        }

        while (i < s.Length && char.IsWhiteSpace(s[i]))
        {
            i++;
        }
    }

    private static bool ReadString(string s, ref int i, out string value)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadString", 2d, $"TranslationFile.ReadString(s={s}, i={i})");
        }

        value = null;
        var sb = new StringBuilder();
        bool closed = false;
        if (i < s.Length && s[i] == '"')
        {
            i++;
            closed = ReadChars(s, ref i, sb);
        }

        if (closed)
        {
            value = sb.ToString();
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadString:end", 2d,
                $"TranslationFile.ReadString: returns {closed} (s={s}, i={i})");
        }

        return closed;
    }

    /// <summary>
    ///     The characters of a text after its opening quote. Expected outcome: true when the closing quote was read,
    ///     false when the text is not closed or has a bad escape.
    /// </summary>
    private static bool ReadChars(string s, ref int i, StringBuilder sb)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadChars", 2d, $"TranslationFile.ReadChars(s={s}, i={i})");
        }

        bool closed = false;
        bool open = true;
        while (open && i < s.Length)
        {
            char c = s[i++];
            if (c == '"')
            {
                closed = true;
                open = false;
            }
            else if (c == '\\')
            {
                open = ReadEscape(s, ref i, sb);
            }
            else
            {
                sb.Append(c);
            }
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadChars:end", 2d, $"TranslationFile.ReadChars: returns {closed}");
        }

        return closed;
    }

    /// <summary>
    ///     The escape after a backslash (\n \r \t \b \f \uXXXX, any other character stands for itself). Expected
    ///     outcome: false when the escape is cut off or the unicode digits are not hex.
    /// </summary>
    private static bool ReadEscape(string s, ref int i, StringBuilder sb)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadEscape", 2d, $"TranslationFile.ReadEscape(s={s}, i={i})");
        }

        bool valid = i < s.Length;
        if (valid)
        {
            char e = s[i++];
            if (e == 'u')
            {
                valid = ReadUnicode(s, ref i, sb);
            }
            else
            {
                sb.Append(Unescaped(e));
            }
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadEscape:end", 2d, $"TranslationFile.ReadEscape: returns {valid}");
        }

        return valid;
    }

    private static char Unescaped(char e)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.Unescaped", 2d, $"TranslationFile.Unescaped(e={e})");
        }

        char unescaped = e;
        switch (e)
        {
            case 'n': unescaped = '\n'; break;
            case 'r': unescaped = '\r'; break;
            case 't': unescaped = '\t'; break;
            case 'b': unescaped = '\b'; break;
            case 'f': unescaped = '\f'; break;
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.Unescaped:end", 2d, $"TranslationFile.Unescaped: returns {unescaped}");
        }

        return unescaped;
    }

    private static bool ReadUnicode(string s, ref int i, StringBuilder sb)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadUnicode", 2d, $"TranslationFile.ReadUnicode(s={s}, i={i})");
        }

        int code = 0;
        bool valid = i + 4 <= s.Length &&
                     int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code);
        if (valid)
        {
            sb.Append((char)code);
            i += 4;
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.ReadUnicode:end", 2d, $"TranslationFile.ReadUnicode: returns {valid}");
        }

        return valid;
    }

    /// Skips a number, true / false / null, or a nested object / array (counted by its brackets, strings skipped).
    private static bool SkipValue(string s, ref int i)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.SkipValue", 2d, $"TranslationFile.SkipValue(s={s}, i={i})");
        }

        int depth = 0;
        int start = i;
        bool skipped = false;
        bool done = false;
        while (!done && i < s.Length)
        {
            char c = s[i];
            if (c == '"')
            {
                done = !ReadString(s, ref i, out _);
            }
            else if (EndsValue(c, depth))
            {
                skipped = i > start;
                done = true;
            }
            else
            {
                depth += DepthChange(c);
                i++;
            }
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.SkipValue:end", 2d, $"TranslationFile.SkipValue: returns {skipped}");
        }

        return skipped;
    }

    private static bool EndsValue(char c, int depth)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.EndsValue", 2d, $"TranslationFile.EndsValue(c={c}, depth={depth})");
        }

        bool ends = depth == 0 && (c == ',' || c == '}' || c == ']');
        return ends;
    }

    private static int DepthChange(char c)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.DepthChange", 2d, $"TranslationFile.DepthChange(c={c})");
        }

        int change = 0;
        if (c == '{' || c == '[')
        {
            change = 1;
        }
        else if (c == '}' || c == ']')
        {
            change = -1;
        }

        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.DepthChange:end", 2d, $"TranslationFile.DepthChange: returns {change}");
        }

        return change;
    }
}
