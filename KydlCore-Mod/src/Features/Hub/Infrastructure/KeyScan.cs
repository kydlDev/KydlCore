// KeyScan.cs - KydlCore 1.3.0 (user 2026-12-19): reads every key setting of every loaded BepInEx plugin, so clashes
// between mods can be found (the pure decisions are in KeyConflictRules).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using UnityEngine;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     The GAME side of the key conflict check: every config entry of a loaded plugin that is a KeyCode or a
///     KeyboardShortcut with a key set becomes a <see cref="KeyOwner" /> (the entry is its handle). A plugin whose GUID
///     starts with com.kydldev. is ours: its keys can be changed in the conflict window.
/// </summary>
internal static class KeyScan
{
    private const string OurPrefix = "com.kydldev.";

    // plugins whose settings could not be read, so the warning is written once
    private static readonly HashSet<string> Unreadable = new();

    /// <summary>Config files that belong to no plugin but are scanned as KydlCore's own (the lab's keys).</summary>
    internal static readonly List<ConfigFile> TestConfigs = new();

    /// <summary>
    ///     Every key setting of every loaded plugin that has a key set. Expected outcome: the list (empty when no
    ///     plugin has a key setting).
    /// </summary>
    internal static List<KeyOwner> Collect()
    {
        var owners = new List<KeyOwner>();
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            if (info.Instance != null)
            {
                Read(info, config => AddConfigKeys(owners, config, info.Metadata.Name,
                    info.Metadata.GUID.StartsWith(OurPrefix, StringComparison.OrdinalIgnoreCase)));
            }
        }

        GameKeyScan.AddTo(owners);
        AddKnownKeys(owners);
        AddObserved(owners);
        foreach (ConfigFile config in TestConfigs)
        {
            AddConfigKeys(owners, config, "KydlCore Lab", true);
        }

        ModLog.Verbose($"KeyScan.Collect: {owners.Count} key setting(s) in {Chainloader.PluginInfos.Count} plugin(s)");
        return owners;
    }

    /// <summary>
    ///     Is this setting a key? Expected outcome: true for a key or a shortcut, also without a key set.
    /// </summary>
    internal static bool IsKey(ConfigEntryBase entry)
    {
        bool key = entry != null &&
                   (entry.SettingType == typeof(KeyCode) || entry.SettingType == typeof(KeyboardShortcut));
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyScan.IsKey", CoreLog.Brief, $"KeyScan.IsKey: returns {key}");
        }

        return key;
    }

    // a mod whose settings cannot be read is left out; the keys of all the others are still compared
    private static void Read(PluginInfo info, Action<ConfigFile> read)
    {
        try
        {
            read(info.Instance.Config);
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyScan.Read", CoreLog.Brief, $"KeyScan.Read: {info.Metadata.Name}");
            }
        }
        catch (Exception e)
        {
            /* last resort: the settings of another mod can fail in any way */
            if (Unreadable.Add(info.Metadata.GUID))
            {
                ModLog.Warn($"KeyScan: {info.Metadata.Name} is left out of the key check - {e.GetType().FullName}: " +
                            e.Message);
            }
        }
    }

    // every key setting of one config file
    private static void AddConfigKeys(List<KeyOwner> owners, ConfigFile config, string modName, bool ours)
    {
        foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in config)
        {
            string text = TextOf(pair.Value) ?? (ours ? null : PlainTextOf(pair.Value));
            if (text != null)
            {
                string context = ours
                    ? KyKey.ContextOf(pair.Value)
                    : KeyConflictRules.ContextForUnknown(text, modName);
                owners.Add(new KeyOwner($"{modName}/{pair.Key.Section}/{pair.Key.Key}", modName, text, ours,
                    pair.Value, context)
                {
                    BlocksUse = ours && KyKey.BlocksUse(pair.Value)
                });
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KeyScan.AddConfigKeys: {modName} (ours {ours}), {owners.Count} key setting(s) now");
        }
    }

    // keys written into another mod's code (the hand-written list): only for plugins that are loaded
    private static void AddKnownKeys(List<KeyOwner> owners)
    {
        List<KnownKey> extra = ReadKnownKeyFile();
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            foreach (KnownKey known in KnownKeys.For(info.Metadata.GUID, extra))
            {
                owners.Add(new KeyOwner($"{known.ModName}/{known.What}", known.ModName, known.Text, false, null,
                    known.Context));
            }
        }

        ModLog.Verbose($"KeyScan.AddKnownKeys: {owners.Count} key setting(s) now");
    }

    // the player's own list (BepInEx\cache\KydlCore\known-keys.txt): written with a few comment lines the first time,
    // so it can be found and extended; read at every scan
    private static List<KnownKey> ReadKnownKeyFile()
    {
        string path = KeyFiles.Path("known-keys.txt");
        if (!File.Exists(path))
        {
            File.WriteAllLines(path, new[]
            {
                "# Keys of other mods that are written into their code, so no settings file shows them.",
                "# One line each:  plugin GUID | mod name | what it does | key | situation (empty = everywhere)",
                "# The key is written like the config does: Shift+E, Alt+F, F9. Lines starting with # are ignored.",
                "# Example:  digi.valheim.shiftfillfromstorage | Shift Fill | Shift + Use on a station | Shift+E | " +
                "stations"
            });
        }

        var list = new List<KnownKey>();
        foreach (string line in File.ReadAllLines(path))
        {
            KnownKey key = KnownKeys.Parse(line);
            if (key != null)
            {
                list.Add(key);
            }
        }

        ModLog.Verbose($"KeyScan.ReadKnownKeyFile: returns {list.Count} key(s) from the player's list");
        return list;
    }

    // two plugins that read the same key down in one frame (the observer): the other plugin is shown on the shortcut of
    // our own setting that uses that key
    private static void AddObserved(List<KeyOwner> owners)
    {
        int added = 0;
        foreach (ObservedClash clash in KeyObserver.Stored())
        {
            KeyOwner mine = owners.Find(o => o.Ours && (o.ModName == clash.ModA || o.ModName == clash.ModB) &&
                                             o.Text.Split('+')[o.Text.Split('+').Length - 1] == clash.Key);
            if (mine != null)
            {
                string other = mine.ModName == clash.ModA ? clash.ModB : clash.ModA;
                owners.Add(new KeyOwner($"{other}/reads {clash.Key}", other, mine.Text, false, null, mine.Context));
                added++;
            }
        }

        ModLog.Verbose($"KeyScan.AddObserved: {added} observed pair(s) matched one of our keys");
    }

    /// <summary>
    ///     The compare text of the keys of every plugin except the one with <paramref name="exceptGuid" /> (the keys
    ///     the hub key must not clash with). Expected outcome: a set, empty when no other plugin has a key.
    /// </summary>
    internal static HashSet<string> TakenByOthers(string exceptGuid)
    {
        var taken = new HashSet<string>();
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            if (info.Instance == null || info.Metadata.GUID == exceptGuid)
            {
                continue;
            }

            Read(info, config => taken.UnionWith(config
                .Select(pair => TextOf(pair.Value) ?? PlainTextOf(pair.Value)).Where(text => text != null)));
        }

        ModLog.Verbose($"KeyScan.TakenByOthers: {taken.Count} key(s) used by other plugins");
        return taken;
    }

    // a mod that keeps its key as plain text ("LeftShift + G")
    private static string PlainTextOf(ConfigEntryBase entry)
    {
        string text = entry.SettingType == typeof(string)
            ? KeyTextRules.Read(entry.Definition.Key, (string)entry.BoxedValue, GameKeyScan.KeyNames)
            : null;
        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyScan.PlainTextOf", CoreLog.Brief, $"KeyScan.PlainTextOf: returns {text ?? "no key"}");
        }

        return text;
    }

    /// <summary>The compare text of a key entry; null for any other entry or for no key.</summary>
    private static string TextOf(ConfigEntryBase entry)
    {
        string text = null;
        if (entry.SettingType == typeof(KeyboardShortcut))
        {
            var shortcut = (KeyboardShortcut)entry.BoxedValue;
            var held = new List<string>();
            foreach (KeyCode modifier in shortcut.Modifiers)
            {
                held.Add(modifier.ToString());
            }

            text = KyKeyRules.Key(shortcut.MainKey.ToString(), held);
        }
        else if (entry.SettingType == typeof(KeyCode))
        {
            text = KyKeyRules.Key(((KeyCode)entry.BoxedValue).ToString(), null);
        }
        else
        {
            if (CoreLog.IsOn())
            {
                ModLog.Every("KeyScan.TextOf", CoreLog.Brief, "KeyScan.TextOf: not a key entry");
            }
        }

        return text;
    }
}
