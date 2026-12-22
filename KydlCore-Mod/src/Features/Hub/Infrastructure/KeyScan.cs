// KeyScan.cs - KydlCore 1.3.0 (user 2026-12-19): reads every key setting of every loaded BepInEx plugin, so clashes
// between mods can be found (the pure decisions are in KeyConflictRules).

using System;
using System.Collections.Generic;
using System.IO;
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
            if (info.Instance == null)
            {
                continue;
            }

            bool ours = info.Metadata.GUID.StartsWith(OurPrefix, StringComparison.OrdinalIgnoreCase);
            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in info.Instance.Config)
            {
                string text = TextOf(pair.Value);
                if (text != null)
                {
                    string id = $"{info.Metadata.Name}/{pair.Key.Section}/{pair.Key.Key}";
                    string context = ours
                        ? KyKey.ContextOf(pair.Value)
                        : KeyConflictRules.ContextForUnknown(text, info.Metadata.Name);
                    owners.Add(new KeyOwner(id, info.Metadata.Name, text, ours, pair.Value, context));
                }
            }
        }

        AddKnownKeys(owners);
        AddObserved(owners);
        foreach (ConfigFile config in TestConfigs)
        {
            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in config)
            {
                string text = TextOf(pair.Value);
                if (text != null)
                {
                    owners.Add(new KeyOwner($"KydlCore Lab/{pair.Key.Section}/{pair.Key.Key}", "KydlCore Lab", text,
                        true, pair.Value, KyKey.ContextOf(pair.Value)));
                }
            }
        }

        ModLog.Verbose($"KeyScan.Collect: {owners.Count} key setting(s) in {Chainloader.PluginInfos.Count} plugin(s)");
        return owners;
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

            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in info.Instance.Config)
            {
                string text = TextOf(pair.Value);
                if (text != null)
                {
                    taken.Add(text);
                }
            }
        }

        ModLog.Verbose($"KeyScan.TakenByOthers: {taken.Count} key(s) used by other plugins");
        return taken;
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
            if (CoreLog.On)
            {
                ModLog.Every("KeyScan.TextOf", CoreLog.Brief, "KeyScan.TextOf: not a key entry");
            }
        }

        return text;
    }
}
