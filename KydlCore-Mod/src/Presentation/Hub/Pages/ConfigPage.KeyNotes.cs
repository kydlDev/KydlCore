// ConfigPage.KeyNotes.cs - The line under a key setting: what else uses the key, or that nothing uses a new key.

using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Features.Hub.Domain;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>The line under a key setting: what else uses the key, or that nothing uses a new key.</summary>
internal sealed partial class ConfigPage
{
    private readonly Dictionary<ConfigEntryBase, Label> _keyNotes = new();

    private void AddKeyNote(VisualElement box, ConfigEntryBase entry)
    {
        bool key = KeyScan.IsKey(entry);
        if (key)
        {
            Label note = UiControls.Note(string.Empty);
            note.name = "kydl-key-note";
            note.style.display = DisplayStyle.None;
            _keyNotes[entry] = note;
            box.Add(note);
        }

        ModLog.Verbose($"ConfigPage.AddKeyNote: {entry.Definition.Key} is a key={key}");
    }

    // changed: the setting that just got a new key; only that one says that nothing else uses it
    private void ShowKeyNotes(ConfigEntryBase changed)
    {
        if (_keyNotes.Count > 0)
        {
            List<KeyOwner> owners = KeyScan.Collect();
            foreach (KeyValuePair<ConfigEntryBase, Label> pair in _keyNotes)
            {
                KeyOwner mine = owners.Find(o => ReferenceEquals(o.Handle, pair.Key));
                ShowKeyNote(pair.Value, mine == null ? null : KeySharingRules.Of(mine, owners),
                    ReferenceEquals(pair.Key, changed));
            }
        }

        ModLog.Verbose($"ConfigPage.ShowKeyNotes: {_keyNotes.Count} key setting(s), changed " +
                       $"{changed?.Definition.Key ?? "none"}");
    }

    private static void ShowKeyNote(Label note, KeySharing sharing, bool changed)
    {
        string text = string.Empty;
        Color color = UiKit.TextDim;
        if (sharing != null && sharing.Same.Count > 0)
        {
            text = Loc.T("kydlcore_keynote_same", Names(sharing.Same));
            color = UiKit.Bad;
        }
        else if (sharing != null && sharing.MayReact.Count > 0)
        {
            text = Loc.T("kydlcore_keynote_may", Names(sharing.MayReact));
        }
        else if (sharing != null && changed)
        {
            text = Loc.T("kydlcore_keynote_unused");
            color = UiKit.Good;
        }
        else
        {
            // a key nobody else uses, or no key: no line
        }

        note.text = text;
        note.style.color = color;
        note.style.display = text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        ModLog.Verbose($"ConfigPage.ShowKeyNote: '{text}'");
    }

    private static string Names(IEnumerable<KeyOwner> owners)
    {
        string names = string.Join(", ", owners.Select(KeyConflictRules.Display).Distinct());
        ModLog.Verbose($"ConfigPage.Names: returns '{names}'");
        return names;
    }
}
