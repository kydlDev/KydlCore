// PieceLearning.cs - SHARED

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED. Learning a build piece the way the game does it (user, 2026-11-04: "every new item the player learns the
///     recipe of is displayed in the normal way of learning something"): the piece goes into the character's known
///     recipes and the game shows its "new piece" unlock popup. A mod decides WHEN (e.g. HaveRequirements postfix for
///     the build menu + a periodic check that calls <see cref="Learn" />); this class only knows the game side.
/// </summary>
public static class PieceLearning
{
    private const string LogPieceLearningKnowsMaterialReturnsFalseLine = "PieceLearning.KnowsMaterial: returns false (line 39)";
    private const string LogPieceLearningLearnReturnsFalseLine = "PieceLearning.Learn: returns false (line 52)";
    private const string LogPieceLearningLearnReturnsFalseLine2 = "PieceLearning.Learn: returns false (line 59)";
    private const string LogPieceLearningLearnReturnsTrueLine = "PieceLearning.Learn: returns true (line 86)";
    private const string LogPieceLearningAddKnown148 = "PieceLearning.AddKnown:148";
    private const string LogPieceLearningAddKnownReturns = "PieceLearning.AddKnown returns";

    private static readonly AccessTools.FieldRef<Player, HashSet<string>> Recipes =
        AccessTools.FieldRefAccess<Player, HashSet<string>>("m_knownRecipes");

    private static readonly AccessTools.FieldRef<Player, HashSet<string>> Materials =
        AccessTools.FieldRefAccess<Player, HashSet<string>>("m_knownMaterial");

    private static MethodInfo _addKnownPiece;

    /// Is this piece in the character's known recipes? Expected outcome: true once learned.
    public static bool KnowsPiece(Player p, Piece piece)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"PieceLearning.KnowsPiece(p={CoreLog.Shown(p)}, piece={CoreLog.Shown(piece)})");
        }

        {
            bool knowsPiece = p != null && piece != null && Recipes(p).Contains(piece.m_name);
            if (CoreLog.On)
            {
                ModLog.Verbose($"PieceLearning.KnowsPiece: returns {CoreLog.Shown(knowsPiece)} (line 30)");
            }

            return knowsPiece;
        }
    }

    /// Has the character discovered this item (prefab name, e.g. "Tar", "Iron")? Expected outcome: true after the first
    /// pick-up.
    public static bool KnowsMaterial(Player p, string itemPrefab)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose(
                $"PieceLearning.KnowsMaterial(p={CoreLog.Shown(p)}, itemPrefab={CoreLog.Shown(itemPrefab)})");
        }

        if (p == null || ObjectDB.instance == null)
        {
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogPieceLearningKnowsMaterialReturnsFalseLine);
                }

                return false;
            }
        }

        GameObject go = ObjectDB.instance.GetItemPrefab(itemPrefab);
        ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
        {
            bool knowsMaterial = drop != null && Materials(p).Contains(drop.m_itemData.m_shared.m_name);
            if (CoreLog.On)
            {
                ModLog.Verbose($"PieceLearning.KnowsMaterial: returns {CoreLog.Shown(knowsMaterial)} (line 44)");
            }

            return knowsMaterial;
        }
    }

    /// Learns the piece with the game's own popup. Expected outcome: true when it was learned NOW (false: unknown
    /// prefab, already known, or the game call failed).
    public static bool Learn(Player p, string piecePrefab)
    {
        if (p == null || ZNetScene.instance == null)
        {
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogPieceLearningLearnReturnsFalseLine);
                }

                return false;
            }
        }

        GameObject go = ZNetScene.instance.GetPrefab(piecePrefab);
        Piece piece = go != null ? go.GetComponent<Piece>() : null;
        if (piece == null || KnowsPiece(p, piece))
        {
            {
                if (CoreLog.On)
                {
                    ModLog.Verbose(LogPieceLearningLearnReturnsFalseLine2);
                }

                return false;
            }
        }

        try
        {
            MethodInfo add = AddKnown();
            if (add != null)
            {
                add.Invoke(p, new object[] { piece });
                {
                    bool knowsPiece = KnowsPiece(p, piece);
                    if (CoreLog.On)
                    {
                        ModLog.Verbose($"PieceLearning.Learn: returns {CoreLog.Shown(knowsPiece)} (line 72)");
                    }

                    return knowsPiece;
                }
            }
        }
        catch (Exception e)
        {
            ModLog.Warn(
                $"PieceLearning: Player.AddKnownPiece failed ({e.GetType().Name}: {e.Message}), using the popup " +
                $"directly");
        }

        ShowPopup(p, piece);

        {
            if (CoreLog.On)
            {
                ModLog.Verbose(LogPieceLearningLearnReturnsTrueLine);
            }

            return true;
        }
    }

    private static MethodInfo AddKnown()
    {
        ModLog.Every(LogPieceLearningAddKnown148, CoreLog.Brief, LogPieceLearningAddKnownReturns);
        return _addKnownPiece ??= AccessTools.Method(typeof(Player), "AddKnownPiece", new[] { typeof(Piece) });
    }

    // the game method is gone: remember the piece ourselves and show the unlock popup
    private static void ShowPopup(Player p, Piece piece)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"PieceLearning.ShowPopup({piece.m_name})");
        }

        Recipes(p).Add(piece.m_name);
        if (MessageHud.instance != null)
        {
            MessageHud.instance.QueueUnlockMsg(piece.m_icon, "$msg_newpiece", piece.m_name);
        }
    }
}
