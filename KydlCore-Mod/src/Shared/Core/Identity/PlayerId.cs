// PlayerId.cs - a player as pure code sees it: game player id and a name for logs.

namespace KydlCore.Core;

/// <summary>
///     A player as pure code sees it: the game's player id (ZDO owner / ZNet peer uid) and a name for logs. 0 = nobody.
/// </summary>
public readonly struct PlayerId
{
    public long Id { get; }
    public string Name { get; }

    public PlayerId(long id, string name)
    {
        if (CoreLog.Due("PlayerId.PlayerId", 2d))
        {
            CoreLog.Verbose($"PlayerId.PlayerId (one in 2 s, D-147)(id={id}, name={name ?? "<none>"})");
        }

        Id = id;
        Name = name ?? "";
    }

    public bool IsNobody => Id == 0;
    public static readonly PlayerId Nobody = new(0, "");

    public override string ToString()
    {
        // the fields themselves, never CoreLog.Shown(this): Shown calls ToString and would loop
        if (CoreLog.Due("PlayerId.ToString", 2d))
        {
            CoreLog.Verbose($"PlayerId.ToString (one in 2 s, D-147): id={Id}, name={Name}, nobody={IsNobody}");
        }

        return IsNobody ? "nobody" : $"{Name} ({Id})";
    }
}
