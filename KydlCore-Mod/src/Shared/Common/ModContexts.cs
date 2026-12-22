// ModContexts.cs - Finds the of a mod

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace KydlCore.Common;

/// <summary>
///     Finds the <see cref="ModContext" /> of a mod. Public entry points of the shared helpers pass
///     <c>Assembly.GetCallingAssembly()</c> (they are NoInlining, so that is the mod).
/// </summary>
public static class ModContexts
{
    private const int Plus16 = 16;

    private static readonly object Gate = new();
    private static readonly Dictionary<Assembly, ModContext> ByAssembly = new();
    private static volatile ModContext[] _all = Array.Empty<ModContext>();
    private static volatile Last _last; // a mod logs thousands of times in a row: the previous answer is the answer

    /// Expected outcome: the one context of this assembly (created on first use, named after the assembly).
    public static ModContext For(Assembly assembly)
    {
        if (assembly == null)
        {
            assembly = typeof(ModContexts).Assembly;
        }

        Last l = _last;
        if (l != null && ReferenceEquals(l.Asm, assembly))
        {
            return l.Ctx;
        }

        lock (Gate)
        {
            if (!ByAssembly.TryGetValue(assembly, out ModContext ctx))
            {
                ctx = new ModContext(assembly.GetName().Name);
                ByAssembly[assembly] = ctx;
                var all = new List<ModContext>(ByAssembly.Values);
                _all = all.ToArray();
            }

            _last = new Last { Asm = assembly, Ctx = ctx };
            return ctx;
        }
    }

    /// Expected outcome: true when at least one mod writes debug lines now (read live: the switch can change any time).
    internal static bool AnyDebugOn()
    {
        foreach (ModContext c in _all)
        {
            if (c.DebugOn != null && ModLog.IsDebugOn(c))
            {
                return true;
            }
        }

        return false;
    }

    /// Test support: puts every context back to "never used" (name = assembly name, no log source, no session line,
    /// empty repeat filter). Expected outcome: true.
    internal static bool ResetAllForTests()
    {
        lock (Gate)
        {
            foreach (ModContext c in ByAssembly.Values)
            {
                c.Name = c.DefaultName;
                c.Source = null;
                c.SessionStarted = false;
                c.DebugOn = null;
                lock (c.RepeatLock)
                {
                    c.LastWritten.Clear();
                    c.OkSeen.Clear();
                    c.EveryLast.Clear();
                }

                c.English = new Dictionary<string, string>();
            }

            return ModLog.ForgetTaken();
        }
    }

    /// Test support: forget the repeat filter of every context (a fresh game launch) but keep their log sources and
    /// sessions. Expected outcome: true.
    internal static bool ResetRepeatsForTests()
    {
        lock (Gate)
        {
            foreach (ModContext c in ByAssembly.Values)
            {
                lock (c.RepeatLock)
                {
                    c.LastWritten.Clear();
                    c.OkSeen.Clear();
                    c.EveryLast.Clear();
                }
            }

            return ModLog.ForgetTaken();
        }
    }

    /// Test support: the context that has been initialised (its session line was written); null when none.
    internal static ModContext AnyInitialisedForTests()
    {
        lock (Gate)
        {
            foreach (ModContext c in ByAssembly.Values)
            {
                if (c.SessionStarted)
                {
                    return c;
                }
            }

            return null;
        }
    }

    /// Every mod's registered English text table (Loc.Register), for the game's localization
    /// (Integrations/Valheim/GameText). Expected outcome: one list entry per mod that registered texts.
    internal static List<KeyValuePair<string, Dictionary<string, string>>> EnglishTables()
    {
        var tables = new List<KeyValuePair<string, Dictionary<string, string>>>();
        lock (Gate)
        {
            foreach (ModContext c in ByAssembly.Values)
            {
                if (c.English != null && c.English.Count > 0)
                {
                    tables.Add(new KeyValuePair<string, Dictionary<string, string>>(c.Name, c.English));
                }
            }
        }

        return tables;
    }

    /// <summary>
    ///     Expected outcome: true and the registered English text when any mod registered <paramref name="key" />
    ///     (Loc.Register); false otherwise.
    /// </summary>
    internal static bool TryEnglish(string key, out string text)
    {
        text = null;
        if (string.IsNullOrEmpty(key))
        {
            return false;
        }

        lock (Gate)
        {
            foreach (ModContext c in ByAssembly.Values)
            {
                if (c.English != null && c.English.TryGetValue(key, out text))
                {
                    return text != null;
                }
            }
        }

        return false;
    }

    /// <summary>
    ///     The players' translation files of every mod for one game language (TranslationFile:
    ///     BepInEx/config/&lt;Mod&gt;
    ///     /translation/&lt;Language&gt;.json). Expected outcome: one table per mod that has a valid file for the
    ///     language (none for English).
    /// </summary>
    internal static List<Dictionary<string, string>> Overlays(string language)
    {
        var tables = new List<Dictionary<string, string>>();
        List<ModContext> all;
        lock (Gate)
        {
            all = new List<ModContext>(ByAssembly.Values);
        }

        foreach (ModContext c in all)
        {
            Dictionary<string, string> t = c.English != null && c.English.Count > 0
                ? TranslationFile.Load(c, language)
                : null;
            if (t != null && t.Count > 0)
            {
                tables.Add(t);
            }
        }

        ModLog.Verbose(
            $"ModContexts.Overlays: language '{language}' - {tables.Count} translation file(s) of {all.Count} mod(s) " +
            $"in use");
        return tables;
    }

    /// <summary>
    ///     A text where the game printed "[key]" for a word it lacks (also inside a longer text, e.g. "[a]: [b]") gets
    ///     the registered English text of each such key back; brackets that are not a registered key stay. Expected
    ///     outcome: the text with every registered "[key]" replaced (the same text when there is none; null stays
    ///     null).
    /// </summary>
    internal static string ReplaceMissing(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('[') < 0)
        {
            return text;
        }

        StringBuilder sb = null;
        int copied = 0;
        int open = text.IndexOf('[');
        while (open >= 0)
        {
            int close = text.IndexOf(']', open + 1);
            if (close < 0)
            {
                break;
            }

            string key = text.Substring(open + 1, close - open - 1);
            int inner = key.LastIndexOf('[');
            if (inner >= 0)
            {
                open += 1 + inner; // "[[key]]": the key starts at the last '[' before the ']'
                continue;
            }

            if (key.Length > 0 && TryEnglish(key, out string english))
            {
                sb ??= new StringBuilder(text.Length + Plus16);
                sb.Append(text, copied, open - copied).Append(english);
                copied = close + 1;
            }

            open = text.IndexOf('[', close + 1);
        }

        if (sb == null)
        {
            return text;
        }

        sb.Append(text, copied, text.Length - copied);
        return sb.ToString();
    }

    /// Test support: the names of all contexts created so far.
    internal static string[] Names()
    {
        lock (Gate)
        {
            var n = new List<string>();
            foreach (ModContext c in ByAssembly.Values)
            {
                n.Add(c.Name);
            }

            return n.ToArray();
        }
    }

    /// D-176: the assembly names of all contexts (a mod's root namespace, which its stack frames name). Expected
    /// outcome: one name per context.
    internal static string[] AssemblyNames()
    {
        lock (Gate)
        {
            var n = new List<string>();
            foreach (ModContext c in ByAssembly.Values)
            {
                n.Add(c.DefaultName);
            }

            return n.ToArray();
        }
    }

    /// <summary>
    ///     Expected outcome: the context of the assembly that declares <paramref name="type" /> (for helpers that are
    ///     handed a mod type, e.g. its InGameTests class).
    /// </summary>
    public static ModContext For(Type type)
    {
        return For(type?.Assembly);
    }

    private sealed class Last
    {
        public Assembly Asm;
        public ModContext Ctx;
    }
}
