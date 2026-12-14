// GameClock.cs - Game-side clock for pure code: Unity's Time.time (seconds since the game started)

using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Integrations.Valheim;

/// <summary>
///     Game-side clock for pure code: Unity's Time.time (seconds since the game started). Public since 1.2.0 (D-105:
///     was a copy in 7 mods).
/// </summary>
public sealed class GameClock : IClock
{
    /// <summary>Seconds since the game started.</summary>
    public float Now => Time.time;
}
