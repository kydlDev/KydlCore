// KyCommand.cs - SHARED (KydlCore 1.2.0, D-104)

using System.Collections.Generic;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.2.0, D-104). A mod's console command: derive from it and hand an instance to
///     <see cref="KyCommands.Add" />. Rule 33: commands exist only in a game where KydlTools is loaded (KyCommands
///     checks it).
/// </summary>
public abstract class KyCommand
{
    /// <summary>What the player types (lower case is used).</summary>
    public abstract string Name { get; }

    /// <summary>One line shown by the game's "help".</summary>
    public abstract string Help { get; }

    /// <summary>True: only usable with devcommands (the game's cheat switch).</summary>
    public virtual bool IsCheat => false;

    /// <summary>Runs the command with the words typed after its name.</summary>
    public abstract void Run(string[] args);

    /// <summary>Tab completion for the first argument (empty = none).</summary>
    public virtual IList<string> Options()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyCommand.Options:27", CoreLog.Brief, "KyCommand.Options returns");
        }

        return new List<string>();
    }
}
