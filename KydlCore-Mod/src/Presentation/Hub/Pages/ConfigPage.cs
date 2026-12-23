// ConfigPage.cs - The page of the auto "Settings" tab (PLAN T-033, D-023): one control for EVERY config entry of a mod,
// grouped

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Ui;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>
///     The page of the auto "Settings" tab (PLAN T-033, D-023): one control for EVERY config entry of a mod, grouped by
///     section. A change in the page is written through <c>ConfigEntryBase.BoxedValue</c> (so the mod's own
///     SettingChanged handlers apply it in game at once); a change made in the .cfg file / by code comes in through
///     <c>ConfigFile.SettingChanged</c> and redraws the page (hot reload, both ways, PROJECT_RULES 17). Which control
///     an entry gets, number reading and the Browsable / IsAdminOnly tags are the pure <see cref="ConfigControlMap" />.
///     Drawing only: tested in game / in the preview, not by unit tests.
/// </summary>
internal sealed partial class ConfigPage : IDisposable
{
    private const long
        PollMs = 250; // the config event can come from the file watcher thread: the page redraws on the UI thread

    private const int TextMax = 256;

    private const float
        FontScale = HubView
            .PageFontScale; // every text of the page is this part of the kit's size (user 2026-10-30: 65%, D-061)

    private const float SliderGapPercent = 6f;

    private const float
        SliderMinWidth =
            170f; // a slider / colour editor never gets narrower; a longer setting name is cut with "..." instead

    // Makes every text of the page smaller by FontScale (the kit's controls set their sizes inline, so the inline value
    // is scaled). D-078 (user 2026-10-30 23:39: the SteveTheTroll Trolls page "autoresizes to a bigger font-size"): a
    // page that builds more of itself later (a new troll chosen in its drop-down) added elements with the kit's full
    // inline sizes after the one-off scaling. Every element is scaled ONCE (marked with ScaledClass), so the scaling
    // can be repeated - KyHub.KeepScaled does that while the page is shown.
    internal const string ScaledClass = "kydl-font-scaled";
    private readonly ModContext _ctx; // the mod whose texts the page shows in the player's language (null: English)

    private readonly ConfigFile _file;

    // text / number boxes by entry: when a write of the page makes the MOD change another entry (a colour row keeps
    // "Hex" in step with Red / Green / Blue), that box is updated in place - no redraw, so a slider that is being
    // dragged is never rebuilt (user 2026-11-16)
    private readonly Dictionary<ConfigEntryBase, Action> _followers = new();
    private readonly string _modSlug;
    private readonly IVisualElementScheduledItem _poll;
    private readonly string[] _sections; // null / empty = every section
    private volatile bool _dirty;

    // ServerSync flips the ReadOnly tag of its entries when this player's admin state arrives or changes, without a
    // SettingChanged event: the page notices by comparing which entries are locked now with what it drew.
    private string _lockSignature = "";
    private bool _writing;

    private ConfigEntryBase _writingEntry; // the entry this page is writing right now

    internal ConfigPage(ConfigFile file, string[] sections = null, ModContext ctx = null)
    {
        _file = file;
        _ctx = ctx;
        _modSlug = KyConfigText.ModSlug(ctx);
        _sections = sections != null && sections.Length > 0 ? sections : null;
        Root.style.flexShrink = 0;
        _file.SettingChanged += OnSettingChanged;
        Fill();
        _poll = Root.schedule.Execute(Poll).Every(PollMs);
        ModLog.Verbose($"ConfigPage: built for {(file == null ? "(no file)" : file.ConfigFilePath)}");
    }

    /// <summary>The page; the hub puts it under the tab row.</summary>
    internal VisualElement Root { get; } = new() { name = "kydl-config-page" };

    /// <summary>Stops listening to the config file (call when the page is thrown away).</summary>
    public void Dispose()
    {
        _file.SettingChanged -= OnSettingChanged;
        KeyCapture.Cancel("page closed");
        if (_poll != null)
        {
            _poll.Pause();
        }

        ModLog.Verbose("ConfigPage: disposed");
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"ConfigPage.OnSettingChanged(sender={CoreLog.Shown(sender)}, e={CoreLog.Shown(e)})");
        }

        if (_writing && ReferenceEquals(e.ChangedSetting, _writingEntry))
        {
            if (CoreLog.IsOn())
            {
                ModLog.Verbose("ConfigPage.OnSettingChanged: returns (line 66)");
            }

            return;
        } // our own write: the control already shows the value

        if (_writing)
        {
            // another entry changed BECAUSE of our write (the mod keeps two entries in step): show its new value
            Action follow;
            if (_followers.TryGetValue(e.ChangedSetting, out follow))
            {
                follow();
            }
            else
            {
                _dirty = true;
            }

            {
                if (CoreLog.IsOn())
                {
                    ModLog.Verbose("ConfigPage.OnSettingChanged: returns (line 73)");
                }

                return;
            }
        }

        _dirty = true;
    }

    private string LockSignature()
    {
        if (CoreLog.Due("ConfigPage.LockSignature", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.LockSignature", CoreLog.Brief, "ConfigPage.LockSignature()");
        }

        var sb = new StringBuilder();
        foreach (ConfigDefinition def in _file.Keys)
        {
            if (InSections(def.Section))
            {
                IEnumerable<object> tags = Tags(_file[def]);
                sb.Append(ConfigControlMap.IsReadOnly(tags) ? '1' : '0')
                    .Append(ConfigControlMap.IsHidden(tags) ? 'h' : 's'); // a tag may change a flag while the game runs
            }
        }

        {
            string toString = sb.ToString();
            if (CoreLog.Due("ConfigPage.LockSignature:92", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.LockSignature:92", CoreLog.Brief,
                    $"ConfigPage.LockSignature: returns {CoreLog.Shown(toString)} (line 92)");
            }

            return toString;
        }
    }

    private void Poll()
    {
        string sig = LockSignature();
        if (sig != _lockSignature)
        {
            _dirty = true;
        }

        if (!_dirty)
        {
            if (CoreLog.IsOn())
            {
                ModLog.Verbose("ConfigPage.Poll: returns (line 99)");
            }

            return;
        }

        _dirty = false;
        ModLog.Verbose("ConfigPage: a setting changed outside the page, redrawing");
        Fill();
    }

    // --- drawing
    // -------------------------------------------------------------------------------------------------------
    private void Fill()
    {
        KeyCapture.Cancel("page redrawn");
        _lockSignature = LockSignature();
        Root.Clear();
        _followers.Clear();
        _keyNotes.Clear();
        var shown = new List<ConfigEntryBase>();
        foreach (ConfigDefinition def in _file.Keys)
        {
            ConfigEntryBase entry = _file[def];
            if (InSections(def.Section) && !ConfigControlMap.IsHidden(Tags(entry)))
            {
                shown.Add(entry);
            }
        }

        foreach (IGrouping<string, ConfigEntryBase> section in
                 shown.GroupBy(e => e.Definition.Section)) // GroupBy keeps the order of first appearance
        {
            Root.Add(UiControls.Heading(Text(KyConfigTextRules.SectionKey(_modSlug, section.Key), section.Key)));
            foreach (ConfigEntryBase entry in section)
            {
                Root.Add(Control(entry));
            }
        }

        if (shown.Count == 0)
        {
            Root.Add(UiControls.Note(Loc.T("kydlcore_hub_no_settings")));
        }

        ShowKeyNotes(null);
        ScaleFonts(Root);
        ModLog.Verbose($"ConfigPage: {shown.Count} setting(s) shown");
    }

    private bool InSections(string section)
    {
        if (CoreLog.Due("ConfigPage.InSections", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.InSections", CoreLog.Brief,
                $"ConfigPage.InSections(section={CoreLog.Shown(section)})");
        }

        {
            bool inSections = _sections == null || Array.IndexOf(_sections, section) >= 0;
            if (CoreLog.Due("ConfigPage.InSections:131", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.InSections:131", CoreLog.Brief,
                    $"ConfigPage.InSections: returns {CoreLog.Shown(inSections)} (line 131)");
            }

            return inSections;
        }
    }

    private static IEnumerable<object> Tags(ConfigEntryBase entry)
    {
        if (CoreLog.Due("ConfigPage.Tags", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.Tags", CoreLog.Brief, $"ConfigPage.Tags(entry={CoreLog.Shown(entry)})");
        }

        {
            object[] tagsResult = entry.Description == null ? null : entry.Description.Tags;
            if (CoreLog.Due("ConfigPage.Tags:137", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.Tags:137", CoreLog.Brief,
                    $"ConfigPage.Tags: returns {CoreLog.Shown(tagsResult)} (line 137)");
            }

            return tagsResult;
        }
    }

    // The text in the player's language (the English one when the mod registered no translation key for it).
    private string Text(string key, string english)
    {
        string text = Loc.TextFor(_ctx, key, english);
        ModLog.Verbose($"ConfigPage.Text: returns '{text}'");
        return text;
    }

    private void AddControlRow(VisualElement box, ConfigEntryBase entry, string key, bool locked, bool serverLocked)
    {
        VisualElement control = locked ? LockedValue(entry) : Make(entry, key);
        bool toggle = control.name == "kydl-toggle";
        if (!toggle)
        {
            Compact(control);
        }

        box.Add(toggle ? control : Row(key, control));
        if (locked)
        {
            box.Add(UiControls.Note(serverLocked
                ? "Set by the server: only an admin can change this."
                : "Admin only: only the host / an admin can change this."));
        }

        ModLog.Verbose($"ConfigPage.AddControlRow: {key} toggle {toggle}, locked {locked}");
    }

    private void AddDescription(VisualElement box, ConfigEntryBase entry)
    {
        string text = entry.Description == null ? null : entry.Description.Description;
        if (!string.IsNullOrEmpty(text))
        {
            box.Add(UiControls.Note(Text(
                KyConfigTextRules.DescriptionKey(_modSlug, entry.Definition.Section, entry.Definition.Key), text)));
        }

        ModLog.Verbose($"ConfigPage.AddDescription: {entry.Definition.Key} has text {!string.IsNullOrEmpty(text)}");
    }

    private VisualElement Control(ConfigEntryBase entry)
    {
        string key = Text(KyConfigTextRules.NameKey(_modSlug, entry.Definition.Section, entry.Definition.Key),
            entry.Definition.Key);
        var box = new VisualElement();
        box.style.flexShrink = 0;
        IEnumerable<object> tags = Tags(entry);
        bool serverLocked =
            ConfigControlMap.IsReadOnly(tags); // ServerSync: this player may not change the server's value
        bool locked = serverLocked || (ConfigControlMap.IsAdminOnly(tags) && !MayEditAdminOnly());
        AddControlRow(box, entry, key, locked, serverLocked);
        AddKeyNote(box, entry);
        AddDescription(box, entry);

        ModLog.Verbose(
            $"ConfigPage: control for {entry.Definition.Section} / {key} " +
            $"({entry.SettingType.Name}){(locked ? " locked" : "")}");
        return box;
    }

    // A client of someone else's server may not change an admin-only entry (the server owns it); in single player and
    // on the host everything is open.
    private static bool MayEditAdminOnly()
    {
        if (CoreLog.Due("ConfigPage.MayEditAdminOnly", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.MayEditAdminOnly", CoreLog.Brief, "ConfigPage.MayEditAdminOnly()");
        }

        {
            bool mayEditAdminOnly = ZNet.instance == null || ZNet.instance.IsServer();
            if (CoreLog.Due("ConfigPage.MayEditAdminOnly:259", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.MayEditAdminOnly:259", CoreLog.Brief,
                    $"ConfigPage.MayEditAdminOnly: returns {CoreLog.Shown(mayEditAdminOnly)} (line 259)");
            }

            return mayEditAdminOnly;
        }
    }

    private static VisualElement LockedValue(ConfigEntryBase entry)
    {
        if (CoreLog.Due("ConfigPage.LockedValue", CoreLog.Brief))
        {
            ModLog.Every("ConfigPage.LockedValue", CoreLog.Brief,
                $"ConfigPage.LockedValue(entry={CoreLog.Shown(entry)})");
        }

        if (entry.BoxedValue is string text && ConfigControlMap.IsWebhook(entry.Definition.Key, text))
        {
            TextField field = UiControls.TextField(text, TextMax, null);
            field.isReadOnly = true;
            ModLog.Verbose($"ConfigPage.LockedValue: returns the covered box of {entry.Definition.Key}");
            return new WebhookField(field);
        }

        {
            Label note = UiControls.Note(entry.GetSerializedValue());
            if (CoreLog.Due("ConfigPage.LockedValue:265", CoreLog.Brief))
            {
                ModLog.Every("ConfigPage.LockedValue:265", CoreLog.Brief,
                    $"ConfigPage.LockedValue: returns {CoreLog.Shown(note)} (line 265)");
            }

            return note;
        }
    }
}
