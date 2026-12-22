// TranslationFile.cs - Translation files of a mod (KydlCore 1.2.4): the mod's English texts are written to
// the mod folder of BepInEx/config

using System;
using System.Collections.Generic;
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
internal static partial class TranslationFile
{
    private static readonly HashSet<string> Moved = new();

    /// <summary>
    ///     A flat JSON object as text: one "key": "value" per line, strings escaped. Expected outcome: the same table
    ///     comes back from <see cref="Parse" />.
    /// </summary>
    internal static string Write(Dictionary<string, string> table)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("TranslationFile.Write", CoreLog.Brief, $"TranslationFile.Write(table={table})");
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
            if (CoreLog.IsOn())
            {
                ModLog.Every("TranslationFile.Write:35", CoreLog.Brief,
                    $"TranslationFile.Write: returns {append} (line 35)");
            }

            return append;
        }
    }

    /// <summary>
    ///     Reads a flat JSON object of strings. Values that are not strings are skipped. Expected outcome: the table;
    ///     an empty table and a <paramref name="problem" /> that says where, when the text is not such an object.
    /// </summary>
    internal static Dictionary<string, string> Parse(string json, out string problem)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("TranslationFile.Parse", CoreLog.Brief, $"TranslationFile.Parse(json={json})");
        }

        var table = new Dictionary<string, string>();
        string s = json ?? "";
        int i = s.Length > 0 && s[0] == '\uFEFF' ? 1 : 0;
        problem = ReadObject(s, ref i, table);
        if (problem != null)
        {
            table.Clear();
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("TranslationFile.Parse:end", CoreLog.Brief,
                $"TranslationFile.Parse: returns {table.Count} text(s), problem {problem}");
        }

        return table;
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
        if (CoreLog.IsOn())
        {
            ModLog.Every("TranslationFile.MoveOld", CoreLog.Brief,
                $"TranslationFile.MoveOld(config={config}, mod={mod})");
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
            if (CoreLog.IsOn())
            {
                ModLog.Every("TranslationFile.MoveOld:ret", CoreLog.Brief,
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
        if (CoreLog.IsOn())
        {
            ModLog.Every("TranslationFile.Folder", CoreLog.Brief, $"TranslationFile.Folder(ctx={ctx})");
        }

        string config = Paths.ConfigPath;
        {
            string folderResult = string.IsNullOrEmpty(config) || ctx == null ? null : MoveOld(config, ctx.Name);
            if (CoreLog.IsOn())
            {
                ModLog.Every("TranslationFile.Folder:127", CoreLog.Brief,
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
                if (CoreLog.IsOn())
                {
                    ModLog.Every("TranslationFile.WriteEnglish:139", CoreLog.Brief,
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
                if (CoreLog.IsOn())
                {
                    ModLog.Every("TranslationFile.WriteEnglish:152", CoreLog.Brief,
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
    ///     empty when English is asked, the file is missing or it is not valid (a bad file is logged once per read).
    /// </summary>
    private static Dictionary<string, string> ParseFile(ModContext ctx, string file)
    {
        Dictionary<string, string> table = Parse(File.ReadAllText(file, Encoding.UTF8), out string problem);
        if (problem != null)
        {
            ModLog.Warn(ctx, $"TranslationFile: '{file}' is ignored - {problem}");
        }

        ModLog.Verbose(ctx, $"TranslationFile.ParseFile: '{file}' -> {table.Count} entries");
        return table;
    }

    internal static Dictionary<string, string> Load(ModContext ctx, string language)
    {
        var table = new Dictionary<string, string>();
        string folder = Folder(ctx);
        if (folder != null && !string.IsNullOrEmpty(language) && language != "English")
        {
            string file = Path.Combine(folder, language + ".json");
            try
            {
                if (File.Exists(file))
                {
                    table = ParseFile(ctx, file);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                ModLog.Warn(ctx, $"TranslationFile: '{file}' not read - {e.GetType().Name}: {e.Message}");
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"TranslationFile.Load: returns {table.Count} text(s) (ctx={ctx}, language={language})");
        }

        return table;
    }
}
