using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     Translation files of a mod (KydlCore 1.2.4): the mod's English texts are written to
///     <c>BepInEx/config/&lt;Mod&gt;/translation/English.json</c> (flat JSON, key -> text) at every start; a player
///     adds <c>German.json</c>, <c>French.json</c> ... next to it (the file name is the game's language name), and its
///     texts are put into the game when that language is selected. A key a language file lacks stays English. Only
///     English ships with the mod; the files are local.
/// </summary>
internal static class TranslationFile
{
    private static readonly HashSet<string> Moved = new();

    /// <summary>
    ///     A flat JSON object as text: one "key": "value" per line, strings escaped. Expected outcome: the same table
    ///     comes back from <see cref="Parse" />.
    /// </summary>
    internal static string Write(Dictionary<string, string> table)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.Write", 2d, $"TranslationFile.Write(table={table})");
        }

        var sb = new StringBuilder("{\n");
        int n = 0;
        if (table != null)
        {
            foreach (KeyValuePair<string, string> kv in table)
            {
                sb.Append("  ").Append(Quote(kv.Key)).Append(": ").Append(Quote(kv.Value ?? ""));
                sb.Append(++n < table.Count ? ",\n" : "\n");
            }
        }

        {
            string append = sb.Append('}').ToString();
            if (CoreLog.On)
            {
                ModLog.Every("TranslationFile.Write:35", 2d, $"TranslationFile.Write: returns {append} (line 35)");
            }

            return append;
        }
    }

    /// <summary>
    ///     Reads a flat JSON object of strings. Values that are not strings are skipped. Expected outcome: the table,
    ///     or null when the text is not such an object (the message says where).
    /// </summary>
    internal static Dictionary<string, string> Parse(string json, out string problem)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.Parse", 2d, $"TranslationFile.Parse(json={json})");
        }

        problem = null;
        var table = new Dictionary<string, string>();
        int i = 0;
        string s = json ?? "";
        if (s.Length > 0 && s[0] == '﻿')
        {
            i = 1;
        }

        Skip(s, ref i);
        if (i >= s.Length || s[i] != '{')
        {
            problem = "no '{' at the start";
            {
                if (CoreLog.On)
                {
                    ModLog.Every("TranslationFile.Parse:58", 2d,
                        $"TranslationFile.Parse: returns null (line 58) - inputs (json={json})");
                }

                return null;
            }
        }

        i++;
        Skip(s, ref i);
        if (i < s.Length && s[i] == '}')
        {
            {
                Dictionary<string, string> parse = table;
                if (CoreLog.On)
                {
                    ModLog.Every("TranslationFile.Parse:65", 2d, $"TranslationFile.Parse: returns {parse} (line 65)");
                }

                return parse;
            }
        }

        while (i < s.Length)
        {
            if (!ReadString(s, ref i, out string key))
            {
                problem = "a key is not a string near position " + i;
                {
                    if (CoreLog.On)
                    {
                        ModLog.Every("TranslationFile.Parse:73", 2d,
                            $"TranslationFile.Parse: returns null (line 73) - inputs (json={json})");
                    }

                    return null;
                }
            }

            Skip(s, ref i);
            if (i >= s.Length || s[i] != ':')
            {
                problem = "no ':' after \"" + key + "\"";
                {
                    if (CoreLog.On)
                    {
                        ModLog.Every("TranslationFile.Parse:80", 2d,
                            $"TranslationFile.Parse: returns null (line 80) - inputs (json={json})");
                    }

                    return null;
                }
            }

            i++;
            Skip(s, ref i);
            if (i < s.Length && s[i] == '"')
            {
                if (!ReadString(s, ref i, out string value))
                {
                    problem = "the text of \"" + key + "\" is not closed";
                    {
                        if (CoreLog.On)
                        {
                            ModLog.Every("TranslationFile.Parse:90", 2d,
                                $"TranslationFile.Parse: returns null (line 90) - inputs (json={json})");
                        }

                        return null;
                    }
                }

                table[key] = value;
            }
            else if (!SkipValue(s, ref i))
            {
                problem = "the value of \"" + key + "\" is not valid";
                {
                    if (CoreLog.On)
                    {
                        ModLog.Every("TranslationFile.Parse:98", 2d,
                            $"TranslationFile.Parse: returns null (line 98) - inputs (json={json})");
                    }

                    return null;
                }
            }

            Skip(s, ref i);
            if (i < s.Length && s[i] == ',')
            {
                i++;
                Skip(s, ref i);
                continue;
            }

            if (i < s.Length && s[i] == '}')
            {
                {
                    Dictionary<string, string> parseResult = table;
                    if (CoreLog.On)
                    {
                        ModLog.Every("TranslationFile.Parse:111", 2d,
                            $"TranslationFile.Parse: returns {parseResult} (line 111)");
                    }

                    return parseResult;
                }
            }

            problem = "no ',' or '}' after \"" + key + "\"";
            {
                if (CoreLog.On)
                {
                    ModLog.Every("TranslationFile.Parse:115", 2d,
                        $"TranslationFile.Parse: returns null (line 115) - inputs (json={json})");
                }

                return null;
            }
        }

        problem = "the object is not closed";
        return null;
    }

    /// <summary>
    ///     The translation folder of a mod: BepInEx/config/&lt;Mod&gt;/translation (user 2026-12-11: everything of a
    ///     mod in the mod's own config folder). The folder an older KydlCore used
    ///     (BepInEx/config/&lt;Mod&gt;-translation) is moved there once, so the players' language files are kept.
    ///     Expected outcome: the new folder path; a failed move is logged and leaves the old folder where it is (never
    ///     throws).
    /// </summary>
    internal static string MoveOld(string config, string mod)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.MoveOld", 2d, $"TranslationFile.MoveOld(config={config}, mod={mod})");
        }

        string folder = Path.Combine(Path.Combine(config, mod), "translation");
        string old = Path.Combine(config, mod + "-translation");
        if (Moved.Add(folder) && Directory.Exists(old) && !Directory.Exists(folder))
        {
            try
            {
                Directory.CreateDirectory(Path.Combine(config, mod));
                Directory.Move(old, folder);
                ModLog.Info("TranslationFile: moved " + old + " to " + folder);
            }
            catch (Exception e)
            {
                ModLog.Warn("TranslationFile: could not move " + old + " to " + folder + ": " + e.GetType().Name +
                            ": " + e.Message);
            }
        }

        {
            string moveOld = folder;
            if (CoreLog.On)
            {
                ModLog.Every("TranslationFile.MoveOld:ret", 2d,
                    $"TranslationFile.MoveOld: returns {moveOld} (old folder {old})");
            }

            return moveOld;
        }
    }

    /// <summary>
    ///     The folder of a mod's translation files (null when BepInEx's config folder is unknown, as in unit tests).
    /// </summary>
    internal static string Folder(ModContext ctx)
    {
        if (CoreLog.On)
        {
            ModLog.Every("TranslationFile.Folder", 2d, $"TranslationFile.Folder(ctx={ctx})");
        }

        string config = Paths.ConfigPath;
        {
            string folderResult = string.IsNullOrEmpty(config) || ctx == null ? null : MoveOld(config, ctx.Name);
            if (CoreLog.On)
            {
                ModLog.Every("TranslationFile.Folder:127", 2d,
                    $"TranslationFile.Folder: returns {folderResult} (line 127)");
            }

            return folderResult;
        }
    }

    /// <summary>
    ///     Writes the mod's English table as English.json when the file differs. Expected outcome: true when the file
    ///     is there
    ///     and current;
    ///     false when there is no folder or the write failed (logged).
    /// </summary>
    internal static bool WriteEnglish(ModContext ctx)
    {
        string folder = Folder(ctx);
        if (folder == null || ctx.English == null || ctx.English.Count == 0)
        {
            {
                if (CoreLog.On)
                {
                    ModLog.Every("TranslationFile.WriteEnglish:139", 2d,
                        $"TranslationFile.WriteEnglish: returns false (line 139) - inputs (ctx={ctx})");
                }

                return false;
            }
        }

        try
        {
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "English.json");
            string text = Write(ctx.English);
            if (!File.Exists(file) || File.ReadAllText(file, Encoding.UTF8) != text)
            {
                File.WriteAllText(file, text, new UTF8Encoding(false));
            }

            {
                if (CoreLog.On)
                {
                    ModLog.Every("TranslationFile.WriteEnglish:152", 2d,
                        $"TranslationFile.WriteEnglish: returns true (line 152) - inputs (ctx={ctx})");
                }

                return true;
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            ModLog.Warn(ctx,
                $"TranslationFile: English.json not written to '{folder}' - {e.GetType().Name}: {e.Message}");
            return false;
        }
    }

    /// <summary>
    ///     The texts of a mod in <paramref name="language" /> from its translation folder. Expected outcome: the table;
    ///     null when English is asked, the file is missing or it is not valid (a bad file is logged once per read).
    /// </summary>
    internal static Dictionary<string, string> Load(ModContext ctx, string language)
    {
        string folder = Folder(ctx);
        if (folder == null || string.IsNullOrEmpty(language) || language == "English")
        {
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(
                        $"TranslationFile.Load: returns null (line 170) - inputs (ctx={ctx}, language={language})");
                }

                return null;
            }
        }

        string file = Path.Combine(folder, language + ".json");
        try
        {
            if (!File.Exists(file))
            {
                {
                    if (CoreLog.On)
                    {
                        ModLog.Verbose(
                            $"TranslationFile.Load: returns null (line 178) - inputs (ctx={ctx}, language={language})");
                    }

                    return null;
                }
            }

            Dictionary<string, string> table = Parse(File.ReadAllText(file, Encoding.UTF8), out string problem);
            if (table == null)
            {
                ModLog.Warn(ctx, $"TranslationFile: '{file}' is ignored - {problem}");
            }

            {
                Dictionary<string, string> load = table;
                if (CoreLog.On)
                {
                    ModLog.Verbose($"TranslationFile.Load: returns {load} (line 187)");
                }

                return load;
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            ModLog.Warn(ctx, $"TranslationFile: '{file}' not read - {e.GetType().Name}: {e.Message}");
            return null;
        }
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
        if (i >= s.Length || s[i] != '"')
        {
            {
                if (CoreLog.On)
                {
                    ModLog.Every("TranslationFile.ReadString:241", 2d,
                        $"TranslationFile.ReadString: returns false (line 241) - inputs (s={s}, i={i})");
                }

                return false;
            }
        }

        var sb = new StringBuilder();
        i++;
        while (i < s.Length)
        {
            char c = s[i++];
            if (c == '"')
            {
                value = sb.ToString();
                {
                    if (CoreLog.On)
                    {
                        ModLog.Every("TranslationFile.ReadString:252", 2d,
                            $"TranslationFile.ReadString: returns true (line 252) - inputs (s={s}, i={i})");
                    }

                    return true;
                }
            }

            if (c != '\\')
            {
                sb.Append(c);
                continue;
            }

            if (i >= s.Length)
            {
                {
                    if (CoreLog.On)
                    {
                        ModLog.Every("TranslationFile.ReadString:263", 2d,
                            $"TranslationFile.ReadString: returns false (line 263) - inputs (s={s}, i={i})");
                    }

                    return false;
                }
            }

            char e = s[i++];
            switch (e)
            {
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case 'b': sb.Append('\b'); break;
                case 'f': sb.Append('\f'); break;
                case 'u':
                    if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber,
                            CultureInfo.InvariantCulture, out int code))
                    {
                        {
                            if (CoreLog.On)
                            {
                                ModLog.Every("TranslationFile.ReadString:278", 2d,
                                    $"TranslationFile.ReadString: returns false (line 278) - inputs (s={s}, i={i})");
                            }

                            return false;
                        }
                    }

                    sb.Append((char)code);
                    i += 4;
                    break;
                default: sb.Append(e); break; // \" \\ \/
            }
        }

        {
            if (CoreLog.On)
            {
                ModLog.Every("TranslationFile.ReadString:288", 2d,
                    $"TranslationFile.ReadString: returns false (line 288) - inputs (s={s}, i={i})");
            }

            return false;
        }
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
        while (i < s.Length)
        {
            char c = s[i];
            if (c == '"')
            {
                if (!ReadString(s, ref i, out _))
                {
                    {
                        if (CoreLog.On)
                        {
                            ModLog.Every("TranslationFile.SkipValue:304", 2d,
                                $"TranslationFile.SkipValue: returns false (line 304) - inputs (s={s}, i={i})");
                        }

                        return false;
                    }
                }

                continue;
            }

            if (c == '{' || c == '[')
            {
                depth++;
            }
            else if (c == '}' || c == ']')
            {
                if (depth == 0)
                {
                    {
                        bool skipValue = i > start;
                        if (CoreLog.On)
                        {
                            ModLog.Every("TranslationFile.SkipValue:318", 2d,
                                $"TranslationFile.SkipValue: returns {skipValue} (line 318)");
                        }

                        return skipValue;
                    }
                }

                depth--;
            }
            else if (c == ',' && depth == 0)
            {
                {
                    bool skipValueResult = i > start;
                    if (CoreLog.On)
                    {
                        ModLog.Every("TranslationFile.SkipValue:325", 2d,
                            $"TranslationFile.SkipValue: returns {skipValueResult} (line 325)");
                    }

                    return skipValueResult;
                }
            }

            i++;
        }

        {
            if (CoreLog.On)
            {
                ModLog.Every("TranslationFile.SkipValue:331", 2d,
                    $"TranslationFile.SkipValue: returns false (line 331) - inputs (s={s}, i={i})");
            }

            return false;
        }
    }
}
