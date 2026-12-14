// PlayerId.cs - a player as pure code sees it: game player id and a name for logs.

using System;

namespace KydlCore.Core;

/// <summary>
///     A player as pure code sees it: the game's player id (ZDO owner / ZNet peer uid) and a name for logs. 0 = nobody.
/// </summary>
public readonly struct PlayerId : IEquatable<PlayerId>
{
    public long Id { get; }
    public string Name { get; }

    public PlayerId(long id, string name)
    {
        if (CoreLog.Due("PlayerId.PlayerId", CoreLog.Brief))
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
        if (CoreLog.Due("PlayerId.ToString", CoreLog.Brief))
        {
            CoreLog.Verbose($"PlayerId.ToString (one in 2 s, D-147): id={Id}, name={Name}, nobody={IsNobody}");
        }

        return IsNobody ? "nobody" : $"{Name} ({Id})";
    }

    /// Same fields, same value (S3898: no boxing when a caller compares two of them). Expected outcome: true when every
    /// field is equal.
    public bool Equals(PlayerId other)
    {
        bool same = (Id, Name).Equals((other.Id, other.Name));
        if (CoreLog.Due("PlayerId.Equals", CoreLog.Brief))
        {
            CoreLog.Verbose($"PlayerId.Equals (one in 2 s, D-147): returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is PlayerId other && Equals(other);
        if (CoreLog.Due("PlayerId.Equals(object)", CoreLog.Brief))
        {
            CoreLog.Verbose($"PlayerId.Equals(object) (one in 2 s, D-147): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (Id, Name).GetHashCode();
        if (CoreLog.Due("PlayerId.GetHashCode", CoreLog.Brief))
        {
            CoreLog.Verbose($"PlayerId.GetHashCode (one in 2 s, D-147): returns {hash}");
        }

        return hash;
    }

    public static bool operator ==(PlayerId left, PlayerId right)
    {
        bool same = left.Equals(right);
        if (CoreLog.Due("PlayerId.operator==", CoreLog.Brief))
        {
            CoreLog.Verbose($"PlayerId.operator== (one in 2 s, D-147): returns {same}");
        }

        return same;
    }

    public static bool operator !=(PlayerId left, PlayerId right)
    {
        bool differ = !left.Equals(right);
        if (CoreLog.Due("PlayerId.operator!=", CoreLog.Brief))
        {
            CoreLog.Verbose($"PlayerId.operator!= (one in 2 s, D-147): returns {differ}");
        }

        return differ;
    }
}
