// KyPadCombo.cs - SHARED (KydlCore 1.2.0, D-177; user 2026-11-28: "every keyboard action gets a gamepad way too")

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.Configuration;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.2.0, D-177; user 2026-11-28: "every keyboard action gets a gamepad way too"). One gamepad
///     combo of a mod action: a config setting of game button names joined with '+' (hold the first ones, press the
///     last; default family "hold LT + LB and press a button", like the KY hub's LT+LB+Select), read once per frame
///     with the game's own ZInput (every controller layout), with the glyph text for key hints, a test press for
///     TestLab, and a warning in the log when two combos of any KydlDev mod (or the hub's) are the same. "None"
///     = no gamepad way.
///     Controller support has not been tested with a real controller.
/// </summary>
public sealed class KyPadCombo
{
    private static readonly List<KyPadCombo> All = new();

    private readonly ModContext _ctx;
    private bool _down;
    private int _frame = -1;
    private string[] _held = new string[0];
    private string _parsedText;
    private string _press;
    private int _testPresses;

    private KyPadCombo(ModContext ctx, ConfigEntry<string> setting, string id)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadCombo.KyPadCombo:36", CoreLog.Brief, "KyPadCombo.KyPadCombo");
        }

        _ctx = ctx;
        Setting = setting;
        Id = id;
    }

    /// <summary>
    ///     "Mod/Section/Key" of the setting: what the log, the clash warning and the test hook kc.padComboPress use.
    /// </summary>
    public string Id { get; }

    /// <summary>The combo setting (game button names joined with '+', or "None").</summary>
    public ConfigEntry<string> Setting { get; }

    /// <summary>The combo as people read it ("LT + LB + D-pad up", or "None").</summary>
    public string Shown => PadComboRules.Shown(Setting != null ? Setting.Value : null);

    /// <summary>
    ///     Binds the combo setting <paramref name="section" /> / <paramref name="key" /> (default
    ///     <paramref name="defaultCombo" />, e.g. "JoyLTrigger+JoyLBumper+JoyDPadUp") for <paramref name="what" />
    ///     ("Opens the small rear-view camera"). Expected outcome: the combo (never null).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static KyPadCombo Bind(ConfigFile config, string section, string key, string defaultCombo, string what)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        string description =
            $"{what} on a gamepad: hold the first buttons and press the last one (game button names joined with '+', " +
            $"default {PadComboRules.Shown(defaultCombo)}). "
            + "None = no gamepad combo. Controller support has not been tested with a real controller.";
        ConfigEntry<string> setting = config.Bind(section, key, defaultCombo, description);
        var combo = new KyPadCombo(ctx, setting, $"{ctx.Name}/{section}/{key}");
        lock (All)
        {
            All.Add(combo);
        }

        // the pressed button is the combo's while its held buttons are held: the game does not also sit / zoom / open
        // the inventory on it (D-177)
        KyPadMask.AddFor(ctx, () => combo.Parse() ? combo._press : null, () => combo.HeldNow(),
            $"{combo.Id} ({combo.Shown}) is held");
        setting.SettingChanged += (_, _) =>
        {
            ModLog.Info(ctx, $"KyPadCombo: {combo.Id} is now {combo.Shown}");
            KyKeyHints.Redraw();
            WarnClashes();
        };
        ModLog.Verbose(ctx, $"KyPadCombo: {combo.Id} bound - {combo.Shown}");
        int clashes = WarnClashes();
        ModLog.Verbose(ctx, $"KyPadCombo.Bind: returns {combo.Id} ({clashes} clash(es))");
        return combo;
    }

    /// <summary>
    ///     Was the combo pressed this frame (all held buttons down, the last one went down this frame), or a test press
    ///     waiting? The same answer for every call in one frame. Expected outcome: true on the press frame only.
    /// </summary>
    public bool Down()
    {
        if (_frame == Time.frameCount)
        {
            if (CoreLog.IsOn())
            {
                ModLog.Every("KyPadCombo.Down:cached", CoreLog.Brief,
                    $"KyPadCombo.Down: {Id} returns {_down} (same frame)");
            }

            return _down;
        }

        _frame = Time.frameCount;
        _down = false;
        if (_testPresses > 0)
        {
            _testPresses--;
            _down = true;
            ModLog.Info(_ctx, $"KyPadCombo: {Id} pressed (test press, {_testPresses} left)");
            return _down;
        }

        if (!Parse())
        {
            if (CoreLog.IsOn())
            {
                ModLog.Every("KyPadCombo.Down:off", CoreLog.Brief,
                    $"KyPadCombo.Down: {Id} returns false (no combo: {Shown})");
            }

            return _down;
        }

        bool all = KyPadMask.RealDown(_press) && HeldNow();
        _down = all;
        if (_down)
        {
            ModLog.Info(_ctx, $"KyPadCombo: {Id} pressed ({Shown})");
        }
        else if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadCombo.Down:" + Id, CoreLog.Brief,
                $"KyPadCombo.Down: {Id} returns false ({Shown} not pressed)");
        }
        else
        {
            // no other case needs anything here
            CoreLog.Verbose("KyPadCombo.Down: logging is off, nothing to write");
        }

        return _down;
    }

    /// <summary>
    ///     Is the whole combo held now (all held buttons and the press button, read past the mask)? For hold actions;
    ///     false for no combo.
    /// </summary>
    public bool Held()
    {
        bool all = Parse() && KyPadMask.RealHeld(_press) && HeldNow();
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadCombo.Held:" + Id, CoreLog.Brief, $"KyPadCombo.Held: {Id} returns {all}");
        }

        return all;
    }

    /// <summary>
    ///     The key-hint glyphs of the combo (the game's sprite text of each bound gamepad button, joined with " + ");
    ///     the readable text without a game.
    /// </summary>
    public string Glyphs()
    {
        if (!Parse() || Localization.instance == null)
        {
            string shown = Shown;
            if (CoreLog.IsOn())
            {
                ModLog.Every("KyPadCombo.Glyphs:text", CoreLog.Brief,
                    $"KyPadCombo.Glyphs: {Id} returns '{shown}' (no combo or no localization)");
            }

            return shown;
        }

        var glyphs = _held.Concat(new[] { _press }).Select(b => Localization.instance.GetBoundKeyString(b, true))
            .ToList();
        string text = PadComboRules.JoinGlyphs(glyphs);
        if (text.Length == 0)
        {
            text = Shown;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadCombo.Glyphs:" + Id, CoreLog.Brief, $"KyPadCombo.Glyphs: {Id} returns '{text}'");
        }

        return text;
    }

    /// <summary>Are all the held buttons of the combo held now (read past the mask)? false for no combo.</summary>
    private bool HeldNow()
    {
        bool all = Parse() && _held.Length > 0;
        if (all)
        {
            foreach (string h in _held)
            {
                all &= KyPadMask.RealHeld(h);
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadCombo.HeldNow:" + Id, CoreLog.Brief, $"KyPadCombo.HeldNow: {Id} returns {all}");
        }

        return all;
    }

    private bool Parse()
    {
        string text = Setting != null ? Setting.Value : null;
        if (!string.Equals(text, _parsedText, StringComparison.Ordinal))
        {
            _parsedText = text;
            if (!PadComboRules.TryParse(text, out _held, out _press))
            {
                _press = null;
            }

            ModLog.Verbose(_ctx, $"KyPadCombo: {Id} read '{text}' - {Shown}");
        }

        bool ok = _press != null;
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadCombo.Parse:" + Id, CoreLog.Normal, $"KyPadCombo.Parse: {Id} returns {ok}");
        }

        return ok;
    }

    /// <summary>
    ///     Test hook kc.padComboPress: the next <see cref="Down" /> of the combo whose id is or ends with
    ///     <paramref name="id" /> is true. Returns the full id, or a "no combo" text.
    /// </summary>
    internal static string PressForTests(string id)
    {
        KyPadCombo found;
        lock (All)
        {
            found = All.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase))
                    ?? All.FirstOrDefault(c => c.Id.EndsWith("/" + id, StringComparison.OrdinalIgnoreCase));
        }

        if (found == null)
        {
            string none = $"no combo '{id}' (known: {List()})";
            ModLog.Warn($"KyPadCombo.PressForTests: {none}");
            return none;
        }

        found._testPresses++;
        ModLog.Info(found._ctx, $"KyPadCombo: test press queued for {found.Id} ({found.Shown})");
        return found.Id;
    }

    /// <summary>Test hook kc.padCombos: every bound combo as "id=shown", joined with "; ".</summary>
    internal static string List()
    {
        string text;
        lock (All)
        {
            text = string.Join("; ", All.Select(c => $"{c.Id}={c.Shown}"));
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadCombo.List", CoreLog.Brief, $"KyPadCombo.List: returns '{text}'");
        }

        return text;
    }

    /// <summary>
    ///     Logs a warning for every two combos that are the same (the hub's open combo included). Expected outcome: the
    ///     number of clashes.
    /// </summary>
    internal static int WarnClashes()
    {
        var pairs = new List<KeyValuePair<string, string>>();
        string hub = ModSettings.HubPadCombo != null ? ModSettings.HubPadCombo.Value : PadRules.DefaultCombo;
        pairs.Add(new KeyValuePair<string, string>("KydlCore/General/Hub Gamepad Combo", hub));
        lock (All)
        {
            pairs.AddRange(All.Select(c =>
                new KeyValuePair<string, string>(c.Id, c.Setting != null ? c.Setting.Value : null)));
        }

        List<string> clashes = PadComboRules.Clashes(pairs.ToArray());
        foreach (string line in clashes)
        {
            ModLog.Warn($"KyPadCombo: gamepad combo clash - {line}; change one of them in the config");
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadCombo.WarnClashes", CoreLog.Brief,
                $"KyPadCombo.WarnClashes: returns {clashes.Count} ({pairs.Count} combo(s))");
        }

        return clashes.Count;
    }
}
