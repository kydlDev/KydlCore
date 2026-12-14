// KyTrader.cs - Which of the game's traders sells an item (KyTrade)

using System;

namespace KydlCore.Core;

/// <summary>Which of the game's traders sells an item (KyTrade).</summary>
[Flags]
public enum KyTrader
{
    /// Nobody.
    None = 0,

    /// Haldor (Black Forest).
    Haldor = 1,

    /// Hildir (Meadows to Mistlands).
    Hildir = 2,

    /// Bog Witch.
    BogWitch = 4
}
