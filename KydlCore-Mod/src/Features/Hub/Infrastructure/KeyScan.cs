// KeyScan.cs - KydlCore 1.3.0 (user 2026-12-19): reads every key setting of every loaded BepInEx plugin, so clashes
// between mods can be found (the pure decisions are in KeyConflictRules).

using System.Collections.Generic;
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

            bool ours = info.Metadata.GUID.StartsWith(OurPrefix, System.StringComparison.OrdinalIgnoreCase);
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
            ModLog.Every("KeyScan.TextOf", CoreLog.Brief, "KeyScan.TextOf: not a key entry");
        }

        return text;
    }
}
