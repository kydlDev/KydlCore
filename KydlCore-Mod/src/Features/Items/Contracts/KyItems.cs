// KyItems.cs - The KY-Items registry: the user's own items and pieces (spec 5, PLAN T-040)

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Items.Domain;
using KydlCore.Features.Items.Infrastructure;
using KydlCore.Integrations.Valheim;
using UnityEngine;

namespace KydlCore.Features.Items.Contracts;

/// <summary>
///     The KY-Items registry: the user's own items and pieces (spec 5, PLAN T-040). Public API of KydlCore. Each mod
///     CONTRIBUTES its items with <see cref="Contribute" /> (namespaced id, owner, display name, prefab, recipe,
///     callbacks; duplicates rejected) - MIGRATION_DECISIONS B13: the registry knows no game code, the game side
///     (adding prefabs / recipes, the build category) is the <see cref="IKyGameSide" /> adapter in
///     src/Integrations/Valheim. LEGACY sources stay until every mod is ported: the KY-Items build category and
///     <see cref="Register" />. One entry per prefab name (the first source wins: Contribute, Register, then legacy).
/// </summary>
[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible",
    Justification =
        "Set once while the plugin starts (or swapped by tests); the other mods read them, so they cannot be readonly")]
public static partial class KyItems
{
    private const string LogKyItemsFind62 = "KyItems.Find:62";
    private const string LogKyItemsFindReturns = "KyItems.Find returns";
    private const string LogKyItemsFindByIdReturnsNullLine = "KyItems.FindById: returns null (line 50)";
    private const string LogKyItemsByMod89 = "KyItems.ByMod:89";
    private const string LogKyItemsByModReturns = "KyItems.ByMod returns";
    private const string LogKyItemsIsUserGuid97 = "KyItems.IsUserGuid:97";
    private const string LogKyItemsIsUserGuidReturns = "KyItems.IsUserGuid returns";

    /// <summary>The build menu category of the user's pieces; never change the string.</summary>
    public const string CategoryName = KyCategory.Name;

    private static readonly KyItemsModel Model = new();
    private static readonly ContributionBook Book = new();
    private static readonly List<KyEntry> Contributed = new(); // Contribute calls; they survive every refresh
    private static readonly List<KyEntry> Explicit = new(); // legacy Register calls
    private static bool _hooked;

    /// <summary>The game side (Valheim). Internal: swapped only by tests / a later adapter.</summary>
    internal static IKyGameSide Game = new ValheimItems();

    /// <summary>
    ///     True once the registry has read the game at least once (after the game registered the items / pieces).
    ///     Before that the list is empty.
    /// </summary>
    public static bool Ready { get; private set; }

    /// <summary>Every entry, in the order found. Never null.</summary>
    public static IReadOnlyList<KyEntry> All => Model.All;

    /// <summary>
    ///     The "KY-Items" build category, or null while no mod has registered it (Core never makes an empty one).
    /// </summary>
    public static Piece.PieceCategory? Category => Game.Category;

    /// <summary>
    ///     Raised (on the main thread) when the set of the user's prefabs changed: the first read that found some, a
    ///     later one, a Contribute / Withdraw.
    /// </summary>
    public static event Action Changed;

    /// <summary>The entry of a prefab name (case ignored), or null.</summary>
    public static KyEntry Find(string prefab)
    {
        ModLog.Every(LogKyItemsFind62, CoreLog.Brief, LogKyItemsFindReturns);
        return Model.Find(prefab);
    }

    /// <summary>The entry of a contribution id ("stevethetroll:slippers", case ignored), or null.</summary>
    public static KyEntry FindById(string id)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyItems.FindById(id={CoreLog.Shown(id)})");
        }

        if (string.IsNullOrEmpty(id))
        {
            if (CoreLog.On)
            {
                ModLog.Verbose(LogKyItemsFindByIdReturnsNullLine);
            }

            return null;
        }

        return Contributed.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The entries one mod registered (its GUID, case ignored).</summary>
    public static IEnumerable<KyEntry> ByMod(string modGuid)
    {
        ModLog.Every(LogKyItemsByMod89, CoreLog.Brief, LogKyItemsByModReturns);
        return Model.ByMod(modGuid);
    }

    /// <summary>
    ///     True for "com.kydldev.*" GUIDs. A mod leaves its own GUID out itself when it lists the others' items.
    /// </summary>
    public static bool IsUserGuid(string guid)
    {
        ModLog.Every(LogKyItemsIsUserGuid97, CoreLog.Brief, LogKyItemsIsUserGuidReturns);
        return KyItemRules.IsUserGuid(guid);
    }

    // Stryker disable all : game code (prefabs, the game side adapter): the rules are unit-tested in KyItemRules /
    // ContributionBook; in-game tests KC-xx
    /// <summary>
    ///     Adds a mod's item / piece to KY-Items (spec 5). The id is "&lt;modid&gt;:&lt;item&gt;" of the owning mod; a
    ///     duplicate id or an already contributed prefab is rejected (also across mods). With RegisterInGame the prefab
    ///     is added to the game too. Expected outcome: Accepted with the normalised id, or Rejected with the reason
    ///     (logged as a warning - a mod's mistake, never silent).
    /// </summary>
    public static KyResult Contribute(KyContribution c)
    {
        string id;
        KyResult refusal = Admit(c, out id);
        if (refusal != null)
        {
            KyResult contribute = refusal;
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyItems.Contribute: returns {CoreLog.Shown(contribute)} (line 68)");
            }

            return contribute;
        }

        KyEntry entry = Make(c.Prefab, c.ModGuid, c.ModGuid, c.Kind, c.Tags, "Contribute");
        entry.Id = id;
        if (!string.IsNullOrEmpty(c.DisplayName))
        {
            entry.NameToken = c.DisplayName;
        }

        Contributed.Add(entry);
        bool listed = Model.Add(entry);
        ModLog.Verbose(
            $"KyItems: contribution '{id}' ({c.Kind} '{c.Prefab.name}') " +
            $"from" +
            $" {c.ModGuid}" +
            $"{(c.RegisterInGame ? ", added to the game" : "")}" +
            $"{(listed ? "" : " (prefab already listed by a legacy source)")}");
        try
        {
            if (c.OnRegistered != null)
            {
                c.OnRegistered(c.Prefab);
            }
        }
        catch (Exception e)
        {
            ModLog.Warn($"KyItems: the OnRegistered callback of '{id}' threw: {e}");
        } // last resort: a mod's callback must not break the registry

        if (Ready)
        {
            RaiseChanged();
        }

        {
            var contributeResult = KyResult.Ok(id, listed ? "" : "listed already");
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyItems.Contribute: returns {CoreLog.Shown(contributeResult)} (line 89)");
            }

            return contributeResult;
        }
    }

    // null = the contribution may go in (its id in `id`); otherwise the refusal to hand back
    private static KyResult Admit(KyContribution c, out string id)
    {
        KyResult refused = Vet(c, out id);
        if (refused != null)
        {
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyItems.Admit: returns {CoreLog.Shown(refused)} (vetting)");
            }

            return refused;
        }

        OperationResponse<int> added = Book.Add(new ContributionRecord(id, c.ModGuid, c.Prefab.name));
        if (!added.IsSuccess)
        {
            KyResult refuse = Refuse(id, added.Reason);
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyItems.Contribute: returns {CoreLog.Shown(refuse)} (line 74)");
            }

            return refuse;
        }

        refused = RegisterGame(c, id);
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyItems.Admit: '{id}' result {CoreLog.Shown(refused)}");
        }

        return refused;
    }

    // nothing, no prefab or a bad id: the refusal; null when the contribution may go on
    private static KyResult Vet(KyContribution c, out string id)
    {
        id = c == null ? "" : c.Id;
        KyResult refused = null;
        if (c == null)
        {
            refused = Refuse("", "no contribution");
        }
        else if (c.Prefab == null)
        {
            refused = Refuse(c.Id, ContributionBook.NoPrefab);
        }
        else
        {
            OperationResponse<string> valid = KyItemRules.ValidateId(c.Id, c.ModGuid);
            if (valid.IsSuccess)
            {
                id = valid.Value;
            }
            else
            {
                refused = Refuse(c.Id, valid.Reason);
            }
        }

        if (CoreLog.On)
        {
            ModLog.Verbose($"KyItems.Vet: id '{id}' result {CoreLog.Shown(refused)}");
        }

        return refused;
    }

    // the game side: when it refuses, the book entry is taken back; null when it took it (or none was asked)
    private static KyResult RegisterGame(KyContribution c, string id)
    {
        KyResult refused = null;
        if (c.RegisterInGame)
        {
            KyResult game = Game.Register(c, id);
            if (!game.Accepted)
            {
                Book.Remove(id);
                refused = Refuse(id, $"the game side refused it: {game.Reason}");
            }
        }

        if (CoreLog.On)
        {
            ModLog.Verbose($"KyItems.RegisterGame('{id}'): result {CoreLog.Shown(refused)}");
        }

        return refused;
    }

    /// <summary>
    ///     Removes a contribution (a mod's feature was switched off: no stale entry stays). Expected outcome: true when
    ///     the id is not listed any more.
    /// </summary>
    public static bool Withdraw(string id)
    {
        KyEntry e = FindById(id);
        Book.Remove(id);
        if (e != null)
        {
            Contributed.Remove(e);
            var next = new KyItemsModel();
            foreach (KyEntry x in Model.All)
            {
                if (!ReferenceEquals(x, e))
                {
                    next.Add(x);
                }
            }

            Model.ReplaceWith(next);
            ModLog.Verbose($"KyItems: contribution '{id}' withdrawn");
            if (Ready)
            {
                RaiseChanged();
            }
        }

        {
            bool findById = FindById(id) == null && !Book.Contains(id);
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyItems.Withdraw: returns {CoreLog.Shown(findById)} (line 106)");
            }

            return findById;
        }
    }

    /// <summary>
    ///     LEGACY (before the spec API; use <see cref="Contribute" />): adds a prefab of the calling mod to the
    ///     registry. Expected outcome: true when it is new; false for a null prefab, an empty mod GUID, or a prefab
    ///     name that is already listed.
    /// </summary>
    public static bool Register(GameObject prefab, string modGuid, KyKind kind, params string[] tags)
    {
        bool refused = prefab == null || string.IsNullOrEmpty(modGuid) || Explicit.Any(e =>
            string.Equals(e.Prefab, prefab.name, StringComparison.OrdinalIgnoreCase));
        bool added = !refused;
        if (refused)
        {
            ModLog.Verbose(
                $"KyItems: Register refused ({(prefab == null ? "no prefab" : prefab.name)}, mod '{modGuid}')");
        }
        else
        {
            KyEntry entry = Make(prefab, modGuid, modGuid, kind, tags, "Register");
            Explicit.Add(entry);
            added = Model.Add(entry);
            ModLog.Verbose(
                $"KyItems: '{prefab.name}' registered by {modGuid} (legacy " +
                $"Register){(added ? "" : " (already found by another source)")}");
            if (added && Ready)
            {
                RaiseChanged();
            }
        }

        {
            bool register = added;
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyItems.Register: returns {CoreLog.Shown(register)} (line 126)");
            }

            return register;
        }
    }

    /// <summary>
    ///     Called once by the ItemsFeature: reads the game each time it has registered all items and pieces. Expected
    ///     outcome: true when hooked.
    /// </summary>
    internal static bool Init()
    {
        if (_hooked)
        {
            bool init = _hooked;
            if (CoreLog.Due("KyItems.Init:135", CoreLog.Brief))
            {
                ModLog.Every("KyItems.Init:135", CoreLog.Brief,
                    $"KyItems.Init: returns {CoreLog.Shown(init)} (line 135)");
            }

            return init;
        }

        _hooked = Game.Hook(Refresh);
        ModLog.Verbose($"KyItems: game side {Game.GetType().Name}{(_hooked ? " hooked" : " NOT hooked")}");
        return _hooked;
    }

    /// <summary>
    ///     Rebuilds the list (contributions first, then legacy Register, then the KY-Items build category) and raises
    ///     Changed when the set of prefabs changed.
    /// </summary>
    internal static void Refresh(string why)
    {
        var next = new KyItemsModel();
        foreach (KyEntry e in Contributed)
        {
            next.Add(e);
        }

        foreach (KyEntry e in Explicit)
        {
            next.Add(e);
        }

        int category = 0;
        Piece.PieceCategory? ky = Category;
        if (ky.HasValue)
        {
            foreach (GameObject go in Game.PiecesIn(ky.Value))
            {
                if (next.Add(Make(go, "", $"build category {CategoryName}", KyKind.Piece, null, "category")))
                {
                    category++;
                }
            }
        }

        bool changed = Model.ReplaceWith(next);
        bool first = !Ready;
        Ready = true;
        ModLog.Verbose("KyItems: " + Model.All.Count + " prefab(s) (" + Contributed.Count + " contributed, " +
                       Explicit.Count + " registered, "
                       + category + " more in the '" + CategoryName + "' category) - " + why +
                       (ky.HasValue ? "" : " - category not registered") + (changed ? " - changed" : ""));
        if (changed || (first && Model.All.Count > 0))
        {
            ItemLookGuard.Check(Model.All);
            RaiseChanged();
        }
    }

    private static KyResult Refuse(string id, string reason)
    {
        ModLog.Warn($"KyItems: contribution '{id}' rejected - {reason}");
        return KyResult.Rejected(id, reason);
    }

    [SuppressMessage("Major Code Smell", "S1696:NullReferenceException should not be caught",
        Justification =
            "The value comes from a game or config object that can go away while it is read; one null check cannot " +
            "cover the whole chain, and the failure is logged")]
    private static KyEntry Make(GameObject go, string guid, string modName, KyKind kind, string[] tags, string source)
    {
        string token = go.name;
        Sprite icon = null;
        try
        {
            ItemDrop drop = go.GetComponent<ItemDrop>();
            Piece piece = go.GetComponent<Piece>();
            if (drop != null)
            {
                ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
                token = shared.m_name;
                icon = shared.m_icons != null && shared.m_icons.Length > 0 ? shared.m_icons[0] : null;
            }
            else if (piece != null)
            {
                token = piece.m_name;
                icon = piece.m_icon;
            }
            else
            {
                icon = KyEntry.DepositIcon(go);
            }
        }
        catch (NullReferenceException e)
        {
            ModLog.Verbose($"KyItems: name / icon of '{go.name}' could not be read: {e.Message}");
        }

        ModLog.Verbose($"KyItems: '{go.name}' ({kind}) from {modName} via {source}");
        return new KyEntry
        {
            Prefab = go.name,
            PrefabObject = go,
            ModGuid = guid ?? "",
            ModName = modName ?? "",
            Kind = kind,
            NameToken = token,
            Icon = icon,
            Tags = tags ?? new string[0],
            Source = source
        };
    }

    private static void RaiseChanged()
    {
        ModLog.Verbose($"KyItems: Changed ({Model.All.Count} prefab(s))");
        try
        {
            Changed?.Invoke();
        }
        catch (Exception e)
        {
            ModLog.Warn($"KyItems: a Changed handler threw: {e}");
        } // last resort: one consumer must not break the others
    }
    // Stryker restore all
}
