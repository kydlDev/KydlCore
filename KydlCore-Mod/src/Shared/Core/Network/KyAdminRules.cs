// KyAdminRules.cs - pure decisions of KyAdmin: does an admin list name a player, is the local player an admin.

using System;
using System.Collections.Generic;
using System.Linq;

namespace KydlCore.Core;

/// <summary>
///     The pure decisions of KyAdmin (unit-tested). Valheim's own client check (ZNet.LocalPlayerIsAdminOrHost) compares
///     the exact text "Steam_7656..." with the admin list the server sent, while the server itself
///     (ZNet.ListContainsId) also accepts the bare number that adminlist.txt usually holds. So an admin of a dedicated
///     server reads "not an admin" on the own client. These rules accept the same forms as the server does.
/// </summary>
public static class KyAdminRules
{
    private const string SteamPrefix = "Steam_";

    /// <summary>
    ///     True when a line of <paramref name="list" /> names <paramref name="userId" /> the way the server reads its
    ///     adminlist.txt: the full id ("Steam_7656...", "Xbox_123..."), and for Steam ids also the bare number. An id
    ///     without a platform prefix counts as a Steam id (as on the server). Lines are trimmed; empty lines never
    ///     match.
    /// </summary>
    public static bool ListNames(IEnumerable<string> list, string userId)
    {
        string full = FullId(userId);
        bool steam = full.StartsWith(SteamPrefix, StringComparison.Ordinal);
        string bare = steam ? full.Substring(SteamPrefix.Length) : null;
        bool named = list != null && full.Length > 0 && list.Any(line => Names(line, full, bare));

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(
                $"KyAdminRules.ListNames: user={full}, steam={steam}, list={(list == null ? "<none>" : "set")} -> " +
                $"named={named}");
        }

        return named;
    }

    /// <summary>
    ///     True when one line of the admin list is the full id, or (Steam ids) the bare number. Lines are trimmed; an
    ///     empty line names nobody.
    /// </summary>
    private static bool Names(string line, string full, string bare)
    {
        string entry = line == null ? "" : line.Trim();
        bool steamNumber = !string.IsNullOrEmpty(bare) && entry == bare;
        bool names = entry.Length > 0 && (entry == full || steamNumber);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyAdminRules.Names: line '{entry}' -> {names}");
        }

        return names;
    }

    /// <summary>
    ///     The server and the host are always admins of their own world. A client trusts the server's answer about
    ///     itself once it has one (<paramref name="serverSays" />), and before that the admin list the game received
    ///     (<paramref name="listNames" />).
    /// </summary>
    public static bool LocalIsAdmin(bool isServer, bool? serverSays, bool listNames)
    {
        bool admin = isServer || (serverSays ?? listNames);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(
                $"KyAdminRules.LocalIsAdmin: server={isServer}, server " +
                $"says={(serverSays.HasValue ? serverSays.Value.ToString() : "<nothing yet>")}, list " +
                $"names={listNames} -> admin={admin}");
        }

        return admin;
    }

    /// <summary>
    ///     The id with its platform prefix: a bare number gets "Steam_" (the server does the same). Expected outcome:
    ///     "" for an empty id.
    /// </summary>
    public static string FullId(string userId)
    {
        string id = userId == null ? "" : userId.Trim();
        string full = id.Length == 0 || id.IndexOf('_') >= 0 ? id : SteamPrefix + id;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyAdminRules.FullId: {userId ?? "<none>"} -> {full}");
        }

        return full;
    }
}
