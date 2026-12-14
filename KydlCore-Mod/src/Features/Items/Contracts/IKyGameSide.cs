// IKyGameSide.cs - The game-side part of KY-Items (MIGRATION_DECISIONS B13): the registry itself knows no game code;
// this capabil

using System;
using System.Collections.Generic;
using UnityEngine;

namespace KydlCore.Features.Items.Contracts;

/// <summary>
///     The game-side part of KY-Items (MIGRATION_DECISIONS B13): the registry itself knows no game code; this
///     capability is implemented by the Valheim adapter (src/Integrations/Valheim/ValheimItems) and could be swapped
///     for another one later.
/// </summary>
internal interface IKyGameSide
{
    /// The "KY-Items" build category (null while no mod has made it).
    Piece.PieceCategory? Category { get; }

    /// Calls `refresh` whenever the game has registered its items / pieces. Expected outcome: true when subscribed.
    bool Hook(Action<string> refresh);

    /// The hammer pieces in a build category.
    IEnumerable<GameObject> PiecesIn(Piece.PieceCategory category);

    /// Adds a contribution's prefab to the game. Expected outcome: Accepted when the game side took it.
    KyResult Register(KyContribution contribution, string id);

    /// Puts the (changed) recipe of a registered contribution on the game's recipe / piece. Expected outcome: true when
    /// it was updated.
    bool RefreshRecipe(KyContribution contribution, string id);
}
