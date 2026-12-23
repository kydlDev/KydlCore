// KeySharingRules.cs - What else a key does: real conflicts, keys that may also react, and conflicts not told yet.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>What the other settings do with the key of one setting.</summary>
internal sealed class KeySharing
{
    internal KeySharing(IReadOnlyList<KeyOwner> same, IReadOnlyList<KeyOwner> mayReact)
    {
        CoreLog.Every("KeySharing.KeySharing", CoreLog.Brief,
            $"KeySharing.KeySharing({same.Count} same, {mayReact.Count} may react)");
        Same = same;
        MayReact = mayReact;
    }

    /// <summary>Settings that are in conflict with it (the conflict window lists them too).</summary>
    internal IReadOnlyList<KeyOwner> Same { get; }

    /// <summary>Settings that may react to the same press; only a note, never a conflict.</summary>
    internal IReadOnlyList<KeyOwner> MayReact { get; }
}

/// <summary>The game-free decisions about keys that are shared, besides <see cref="KeyConflictRules" />.</summary>
internal static class KeySharingRules
{
    /// <summary>Seconds the conflict window stays open after the last conflict is gone.</summary>
    internal const int CloseAfterSeconds = 30;

    /// <summary>The situation "the player walks around": for the game's own controls the same as everywhere.</summary>
    internal const string Playing = "playing";

    /// <summary>
    ///     Does a key of a mod take a control of the game away? Only when both act whenever the player walks around: a
    ///     key for one situation ("riding") shares the game's key on purpose. Expected outcome: false when none or both
    ///     belong to the game.
    /// </summary>
    internal static bool TakesGameKey(KeyOwner a, KeyOwner b)
    {
        KeyOwner game = a.Game ? a : b;
        KeyOwner mod = a.Game ? b : a;
        bool walking = game.Context == null && (mod.Context == null || mod.Context == Playing);
        bool takes = game.Game && !mod.Game && walking;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeySharingRules.TakesGameKey", CoreLog.Brief,
                $"KeySharingRules.TakesGameKey({a.Id}, {b.Id}): returns {takes}");
        }

        return takes;
    }

    /// <summary>
    ///     May <paramref name="other" /> react to a press of <paramref name="mine" /> (or the other way round) without
    ///     being a conflict: the same key, one of them with the held keys of the other plus none or more (E and
    ///     Shift+E). Settings of the same mod, two KydlDev keys for different situations, and what the mod holds back
    ///     itself do not count.
    /// </summary>
    internal static bool MayReact(KeyOwner mine, KeyOwner other)
    {
        bool sameKey = mine.Ours && mine.ModName != other.ModName && SameKeyWithMore(mine.Text, other.Text);
        bool conflict = mine.Text == other.Text && KeyConflictRules.Clash(mine, other);
        bool may = sameKey && !conflict && !Apart(mine, other);
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeySharingRules.MayReact", CoreLog.Brief,
                $"KeySharingRules.MayReact({mine.Id}, {other.Id}): returns {may}");
        }

        return may;
    }

    // settings that never act on the same press: two situations, a Use key the mod holds back, a menu and the world
    private static bool Apart(KeyOwner mine, KeyOwner other)
    {
        bool situations = other.Ours && mine.Context != null && other.Context != null && mine.Context != other.Context;
        bool heldBack = other.Game && mine.BlocksUse && other.Button == GameKeyRules.Use;
        bool menu = other.Context == GameKeyRules.Menus && mine.Context != null;
        bool apart = situations || heldBack || menu;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeySharingRules.Apart", CoreLog.Brief,
                $"KeySharingRules.Apart({mine.Id}, {other.Id}): returns {apart}");
        }

        return apart;
    }

    /// <summary>
    ///     What the other settings do with the key of <paramref name="mine" />. Expected outcome: two empty lists for a
    ///     key that is free.
    /// </summary>
    internal static KeySharing Of(KeyOwner mine, IEnumerable<KeyOwner> owners)
    {
        KeyOwner[] others = owners.Where(o => !ReferenceEquals(o, mine)).ToArray();
        var sharing = new KeySharing(
            others.Where(o => o.Text == mine.Text && KeyConflictRules.Clash(mine, o)).ToArray(),
            others.Where(o => MayReact(mine, o)).ToArray());
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeySharingRules.Of({mine.Id}): {sharing.Same.Count} the same, {sharing.MayReact.Count} " +
                            $"may react");
        }

        return sharing;
    }

    /// <summary>
    ///     The conflicts the player was not told about yet in this game: one is known by its key and its settings. The
    ///     window opens in the middle of the game only for these.
    /// </summary>
    internal static List<KeyConflict> NotTold(IEnumerable<KeyConflict> conflicts, ISet<string> told)
    {
        var fresh = conflicts.Where(c => !told.Contains(Signature(c))).ToList();
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeySharingRules.NotTold: returns {fresh.Count} conflict(s)");
        }

        return fresh;
    }

    /// <summary>One conflict as a text: the key and its settings, in any order the same.</summary>
    internal static string Signature(KeyConflict conflict)
    {
        string signature = conflict.Text + "|" +
                           string.Join("|", conflict.Owners.Select(o => o.Id).OrderBy(id => id,
                               StringComparer.Ordinal));
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeySharingRules.Signature: returns {signature}");
        }

        return signature;
    }

    /// <summary>
    ///     Full seconds until the window closes by itself, <paramref name="solvedFor" /> seconds after the last
    ///     conflict was solved. Expected outcome: never below 0.
    /// </summary>
    internal static int SecondsLeft(float solvedFor)
    {
        int left = Math.Max(0, (int)Math.Ceiling(CloseAfterSeconds - solvedFor));
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeySharingRules.SecondsLeft", CoreLog.Brief,
                $"KeySharingRules.SecondsLeft({solvedFor}): returns {left}");
        }

        return left;
    }

    private static bool SameKeyWithMore(string a, string b)
    {
        string[] keysA = (a ?? string.Empty).Split('+');
        string[] keysB = (b ?? string.Empty).Split('+');
        bool same = !string.IsNullOrEmpty(a) && keysA.Last() == keysB.Last() &&
                    (keysA.All(k => keysB.Contains(k)) || keysB.All(k => keysA.Contains(k)));
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeySharingRules.SameKeyWithMore", CoreLog.Brief,
                $"KeySharingRules.SameKeyWithMore({a}, {b}): returns {same}");
        }

        return same;
    }
}
