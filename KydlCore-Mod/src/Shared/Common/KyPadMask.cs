// KyPadMask.cs - SHARED (KydlCore 1.2.0, D-177; user 2026-11-28: GunPowdered's crank turns with the D-pad "and the game
// gets no

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.2.0, D-177; user 2026-11-28: GunPowdered's crank turns with the D-pad "and the game gets no
///     D-pad press then"). A mod claims a gamepad button while a condition holds (the player looks at the crank): every
///     game button bound to the same physical control (D-pad up is also the game's hotbar-use, zoom and forsaken-power
///     button in some layouts) then reads as not pressed / held / released for everyone, and the mod reads the real
///     button with <see cref="RealDown" /> / <see cref="RealHeld" />. The physical control comes from the game's own
///     bindings (ZInput button definitions), so every controller layout is covered. Controller support has not been
///     tested with a real controller.
/// </summary>
public static class KyPadMask
{
    private static readonly List<Claim> Claims = new();
    private static readonly Dictionary<string, string[]> PathsByName = new(StringComparer.Ordinal);
    private static readonly HashSet<string> ActivePaths = new(StringComparer.OrdinalIgnoreCase);
    private static int _frame = -1;
    private static bool _bypass;
    private static bool _evaluating;
    private static FieldInfo _buttonsField;
    private static bool _layoutHooked;

    /// <summary>
    ///     While <paramref name="when" /> is true, the physical control of the game button
    ///     <paramref name="gameButton" /> ("JoyDPadUp") is the mod's: the game and other mods see it as not pressed.
    ///     <paramref name="why" /> goes into the log. Expected outcome: true when the claim is kept.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Add(string gameButton, Func<bool> when, string why)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        if (string.IsNullOrEmpty(gameButton) || when == null)
        {
            ModLog.Warn(ctx, $"KyPadMask.Add: not kept - button '{gameButton}', condition {when != null}");
            return false;
        }

        bool kept = AddFor(ctx, () => gameButton, when, why);
        ModLog.Verbose(ctx, $"KyPadMask.Add: returns {kept}");
        return kept;
    }

    /// <summary>
    ///     KyPadCombo: the claimed button can change with a setting (the combo's pressed button). Expected outcome:
    ///     true when kept.
    /// </summary>
    internal static bool AddFor(ModContext ctx, Func<string> gameButton, Func<bool> when, string why)
    {
        lock (Claims)
        {
            Claims.Add(new Claim { Ctx = ctx, ButtonOf = gameButton, When = when, Why = why ?? "" });
        }

        ModLog.Verbose(ctx, $"KyPadMask: {gameButton()} claimed while {why} ({Claims.Count} claim(s))");
        return true;
    }

    private static string SafeButton(Claim c)
    {
        string b;
        try
        {
            b = c.ButtonOf() ?? "";
        }
        catch (Exception e)
        {
            ModLog.Warn(c.Ctx, $"KyPadMask: the button of a claim ({c.Why}) threw {e.GetType().Name}: {e.Message}");
            b = "";
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.SafeButton", CoreLog.Normal, $"KyPadMask.SafeButton: returns '{b}' ({c.Why})");
        }

        return b;
    }

    /// <summary>
    ///     The real state of a game button, past the mask: pressed this frame. Expected outcome: what the controller
    ///     did.
    /// </summary>
    public static bool RealDown(string gameButton)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.RealDown:93", CoreLog.Brief, "KyPadMask.RealDown");
        }

        return Real(() => ZInput.GetButtonDown(gameButton), "RealDown", gameButton);
    }

    /// <summary>The real state of a game button, past the mask: held now.</summary>
    public static bool RealHeld(string gameButton)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.RealHeld:99", CoreLog.Brief, "KyPadMask.RealHeld");
        }

        return Real(() => ZInput.GetButton(gameButton), "RealHeld", gameButton);
    }

    private static bool Real(Func<bool> read, string what, string gameButton)
    {
        bool before = _bypass;
        _bypass = true;
        bool result;
        try
        {
            result = read();
        }
        finally
        {
            _bypass = before;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask." + what + ":" + gameButton, CoreLog.Brief,
                $"KyPadMask.{what}({gameButton}): returns {result}");
        }

        return result;
    }

    /// <summary>Test hook kc.padMask: the claims as "button=on/off (why)" joined with "; ", worked out now.</summary>
    internal static string Describe()
    {
        var parts = new List<string>();
        lock (Claims)
        {
            foreach (Claim c in Claims)
            {
                parts.Add($"{c.Button}={(SafeWhen(c) ? "on" : "off")} ({c.Why})");
            }
        }

        string text = string.Join("; ", parts);
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.Describe", CoreLog.Brief, $"KyPadMask.Describe: returns '{text}'");
        }

        return text;
    }

    /// <summary>
    ///     ZInput.TryGetButtonState prefix: is this game button's control claimed this frame? Expected outcome: true =
    ///     the game reads "not pressed".
    /// </summary>
    internal static bool Blocks(ZInput input, string name)
    {
        bool idle = _bypass || _evaluating || Claims.Count == 0;
        bool blocked = false;
        string why = "none claimed";
        if (!idle && input != null && name != null)
        {
            Refresh(input);
            string hit = ActivePaths.Count == 0 ? null : ClaimedPath(input, name);
            blocked = hit != null;
            why = hit == null ? "not claimed" : $"{hit} is claimed - the game reads it as not pressed";
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.Blocks:" + blocked, CoreLog.Normal,
                $"KyPadMask.Blocks: {name} returns {blocked} ({why}; bypass {_bypass})");
        }

        return blocked;
    }

    private static string ClaimedPath(ZInput input, string name)
    {
        string hit = null;
        foreach (string p in PathsOf(input, name))
        {
            if (hit == null && ActivePaths.Contains(p))
            {
                hit = p;
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.ClaimedPath", CoreLog.Normal,
                $"KyPadMask.ClaimedPath({name}): returns {hit ?? "none"}");
        }

        return hit;
    }

    private static void Refresh(ZInput input)
    {
        if (_frame == Time.frameCount)
        {
            if (CoreLog.IsOn())
            {
                ModLog.Every("KyPadMask.Refresh:same", CoreLog.Normal,
                    "KyPadMask.Refresh: this frame's claims are known");
            }

            return;
        }

        _frame = Time.frameCount;
        ActivePaths.Clear();
        if (!_layoutHooked)
        {
            ZInput.OnInputLayoutChanged += () =>
            {
                PathsByName.Clear();
                ModLog.Verbose("KyPadMask: controller layout changed - bindings read again");
            };
            _layoutHooked = true;
        }

        _evaluating = true;
        try
        {
            EvaluateClaims(input);
        }
        finally
        {
            _evaluating = false;
        }
    }

    private static void EvaluateClaims(ZInput input)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.EvaluateClaims", CoreLog.Normal, "KyPadMask.EvaluateClaims");
        }

        lock (Claims)
        {
            foreach (Claim c in Claims)
            {
                bool on = SafeWhen(c);
                if (on != c.WasOn)
                {
                    c.WasOn = on;
                    ModLog.Info(c.Ctx,
                        $"KyPadMask: {c.Button} {(on ? "claimed" : "given back to the game")} ({c.Why})");
                }

                string button = c.Button;
                if (on && button.Length > 0)
                {
                    foreach (string p in PathsOf(input, button))
                    {
                        ActivePaths.Add(p);
                    }
                }
            }
        }
    }

    private static bool SafeWhen(Claim c)
    {
        try
        {
            bool on = c.When();
            if (CoreLog.IsOn())
            {
                ModLog.Every("KyPadMask.SafeWhen:" + c.Button, CoreLog.Brief,
                    $"KyPadMask.SafeWhen: {c.Button} ({c.Why}) returns {on}");
            }

            return on;
        }
        catch (Exception e)
        {
            ModLog.Warn(c.Ctx,
                $"KyPadMask: the condition of {c.Button} ({c.Why}) threw {e.GetType().Name}: {e.Message} - not " +
                $"claimed");
            return false;
        }
    }

    /// <summary>
    ///     The gamepad control paths ("&lt;Gamepad&gt;/dpad/up") a game button is bound to, from ZInput's button
    ///     definition (read once per layout).
    /// </summary>
    private static string[] PathsOf(ZInput input, string name)
    {
        if (PathsByName.TryGetValue(name, out string[] cached))
        {
            if (CoreLog.IsOn())
            {
                ModLog.Every("KyPadMask.PathsOf:cached", CoreLog.Normal,
                    $"KyPadMask.PathsOf: {name} -> {cached.Length} path(s) (cached)");
            }

            return cached;
        }

        var paths = new List<string>();
        try
        {
            ReadBindings(input, name, paths);
        }
        catch (Exception e)
        {
            ModLog.Warn(
                $"KyPadMask: reading the binding of '{name}' threw {e.GetType().Name}: {e.Message} - it is never " +
                $"claimed");
        }

        string[] result = paths.ToArray();
        PathsByName[name] = result;
        ModLog.Verbose(
            $"KyPadMask: '{name}' is bound to " +
            $"{(result.Length == 0 ? "no gamepad control" : string.Join(", ", result))}");
        return result;
    }

    // what the game binds to the button, read from its input system by reflection (null-safe at every step)
    private static void ReadBindings(ZInput input, string name, List<string> paths)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.ReadBindings", CoreLog.Normal, $"KyPadMask.ReadBindings(name={name})");
        }

        if (BindingsOf(input, name) is IEnumerable bindings)
        {
            AddGamepadPaths(bindings, paths);
        }
    }

    private static object BindingsOf(ZInput input, string name)
    {
        _buttonsField ??= AccessTools.Field(typeof(ZInput), "m_buttons");
        object bindings = null;
        if (_buttonsField?.GetValue(input) is IDictionary buttons && buttons.Contains(name))
        {
            bindings = PropertyOf(PropertyOf(buttons[name], "ButtonAction"), "bindings");
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.BindingsOf", CoreLog.Normal,
                $"KyPadMask.BindingsOf({name}): returns {(bindings == null ? "none" : "bindings")}");
        }

        return bindings;
    }

    private static object PropertyOf(object o, string property)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.PropertyOf", CoreLog.Brief,
                $"KyPadMask.PropertyOf(o={CoreLog.Shown(o)}, property={CoreLog.Shown(property)})");
        }

        object result = o?.GetType().GetProperty(property)?.GetValue(o, null);

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.PropertyOf:returns", CoreLog.Brief,
                $"KyPadMask.PropertyOf: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    private static void AddGamepadPaths(IEnumerable bindings, List<string> paths)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyPadMask.AddGamepadPaths", CoreLog.Normal,
                $"KyPadMask.AddGamepadPaths({paths.Count} known)");
        }

        foreach (object b in bindings)
        {
            string path = b.GetType().GetProperty("effectivePath")?.GetValue(b, null) as string;
            if (!string.IsNullOrEmpty(path) && path.StartsWith("<Gamepad>", StringComparison.OrdinalIgnoreCase))
            {
                paths.Add(path);
            }
        }
    }

    private sealed class Claim
    {
        internal Func<string> ButtonOf;
        internal ModContext Ctx;
        internal bool WasOn;
        internal Func<bool> When;
        internal string Why;
        internal string Button => SafeButton(this);
    }
}
