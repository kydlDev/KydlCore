// Loc.cs - SHARED (KydlCore.dll)

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore.dll). Player-facing text of a mod, English only (user, 2026-10-22: no German / other
///     languages), put into the game's own localization (KydlCore 1.2.0, D-104). Every key starts with the mod's own
///     prefix (e.g. "epl_"), so two mods never fight over a key. The table is kept per CALLING mod
///     (<see cref="ModContext" />). Keep the tables in the mod's Unity UI folder (UiText.cs) when the Unity preview
///     shows them too.
/// </summary>
[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible",
    Justification =
        "Set once while the plugin starts (or swapped by tests); the other mods read them, so they cannot be readonly")]
public static class Loc
{
    private const string LogLocRegister33 = "Loc.Register:33";
    private const string LogLocRegisterReturns = "Loc.Register returns";
    private const string LogLocToken65 = "Loc.Token:65";
    private const string LogLocTokenReturns = "Loc.Token returns";

    /// <summary>
    ///     Hands a table to the game when its Localization already exists (set by Plugin.Awake to
    ///     Integrations/Valheim/GameText; null in the unit tests).
    /// </summary>
    internal static Func<Dictionary<string, string>, int> GameSink;

    /// Once, from Plugin.Awake, before any piece / item is added. Expected outcome: the English table is in use for T()
    /// before the game runs.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Register(Dictionary<string, string> en)
    {
        ModLog.Every(LogLocRegister33, CoreLog.Brief, LogLocRegisterReturns);
        return Register(ModContexts.For(Assembly.GetCallingAssembly()), en);
    }

    internal static bool Register(ModContext ctx, Dictionary<string, string> en)
    {
        // 1.2.4 (user 2026-12-11, French game: every SteveTheTroll text showed as [key]): a mod may register several
        // tables (SteveTheTroll: UiText.En, then HubText.En). The second call used to REPLACE the first, so after a
        // language change (the game clears its table, GameText adds every mod's table again) only the last table came
        // back. Now the tables of one mod are merged (a key registered again takes the newer text); the caller's own
        // dictionary is never changed.
        var merged = new Dictionary<string, string>(ctx.English ?? new Dictionary<string, string>());
        if (en != null)
        {
            foreach (KeyValuePair<string, string> kv in en)
            {
                merged[kv.Key] = kv.Value;
            }
        }

        ctx.English = merged;
        TranslationFile.WriteEnglish(ctx); // the reference file a player copies to translate (1.2.4)
        int now = GameSink != null ? GameSink(en ?? new Dictionary<string, string>()) : 0;
        ModLog.Verbose(ctx,
            $"Loc: {en?.Count ?? 0} English text(s) registered ({ctx.English.Count} in all for this mod), {now} put " +
            $"into the game now (the rest when the " +
            $"game loads its language)");
        return en == null || ctx.English.Count >= en.Count;
    }

    /// Older mods still pass a German table: it is ignored (English only, user 2026-10-22). Kept only so those mods
    /// still
    /// build;
    /// drop their German table and call Register(en) when they are next changed.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Register(Dictionary<string, string> en, Dictionary<string, string> de)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        if (de != null)
        {
            ModLog.Verbose(ctx, $"Loc: a German table ({de.Count} text(s)) was passed and is ignored - English only");
        }

        return Register(ctx, en);
    }

    /// "$key" for names / descriptions that Valheim localizes itself.
    public static string Token(string key)
    {
        ModLog.Every(LogLocToken65, CoreLog.Brief, LogLocTokenReturns);
        return $"${key}";
    }

    /// Localized text for a key, {0} {1} ... replaced by args (filled in here: Localize(text, words) left the {0} in
    /// hover texts).
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string T(string key, params string[] args)
    {
        if (CoreLog.Due("Loc.T", CoreLog.Brief))
        {
            ModLog.Every("Loc.T", CoreLog.Brief, $"Loc.T(key={CoreLog.Shown(key)})");
        }

        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        Localization l = Localization.instance;
        string s;
        if (l != null)
        {
            s = l.Localize($"${key}");
        }
        else if (!ctx.English.TryGetValue(key, out s))
        {
            s = key;
        }

        s ??= key;

        s = ModContexts
            .ReplaceMissing(
                // 1.2.4: a "[key]" the game printed for a word of this mod never reaches the player, whatever patch
                // order or mod clears the table
                s);

        if (args != null)
        {
            for (int i = 0; i < args.Length; i++)
            {
                s = s.Replace($"{{{i}}}", args[i]);
            }
        }

        {
            string tResult = s;
            if (CoreLog.Due("Loc.T:70", CoreLog.Brief))
            {
                ModLog.Every("Loc.T:70", CoreLog.Brief, $"Loc.T: returns {CoreLog.Shown(tResult)} (line 70)");
            }

            return tResult;
        }
    }

    /// <summary>
    ///     The text of a key registered by a mod (KyConfigText: the F6 page), in the game's language. A mod that did not
    ///     register the key, or a language without it, shows the <paramref name="english" /> text. Expected outcome: never
    ///     null, never a "[key]".
    /// </summary>
    internal static string TextFor(ModContext ctx, string key, string english)
    {
        string text = english;
        if (ctx != null && ctx.English.ContainsKey(key))
        {
            Localization l = Localization.instance;
            string shown = l != null ? ModContexts.ReplaceMissing(l.Localize($"${key}")) : ctx.English[key];
            if (!string.IsNullOrEmpty(shown) && shown.IndexOf('[') != 0)
            {
                text = shown;
            }
        }

        ModLog.Verbose($"Loc.TextFor: returns '{text}' for {key}");
        return text;
    }
}
