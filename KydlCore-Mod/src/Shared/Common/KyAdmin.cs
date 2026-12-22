// KyAdmin.cs - SHARED (KydlCore 1.3.0): is the local player, or the sender of a message, an admin of this world.

using System;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0). The one admin check of every KydlDev mod. Do not call the game's
///     <c>ZNet.LocalPlayerIsAdminOrHost()</c> on a client: it compares the exact text "Steam_7656..." with the admin
///     list, so an admin whose adminlist.txt line is the bare number (the usual form, which the server accepts) reads
///     "not an admin" on the own client. <see cref="IsLocalAdmin" /> asks the server's own answer instead (KydlCore's
///     settings sync sends it to every player at login and when adminlist.txt changes) and before that reads the admin
///     list the way the server does. On the server, <see cref="IsAdmin" /> checks the sender of a message. The server
///     always decides: a client-side yes only shows controls, the server checks the sender again.
/// </summary>
public static class KyAdmin
{
    private const double LogSeconds = 10d;
    private static ZNet _session;
    private static bool? _serverSays;

    /// <summary>
    ///     True on the server and the host; on a client true when the server said this player is an admin (or, before
    ///     its answer came, when the admin list names the player). False outside a world.
    /// </summary>
    public static bool IsLocalAdmin
    {
        get
        {
            ZNet net = ZNet.instance;
            bool server = net != null && net.IsServer();
            bool? says = net != null && ReferenceEquals(net, _session) ? _serverSays : null;
            bool listed = net != null && !server && says == null && ListNamesLocalUser(net);
            bool admin = net != null && KyAdminRules.LocalIsAdmin(server, says, listed);

            if (CoreLog.IsOn())
            {
                ModLog.Every("KyAdmin.IsLocalAdmin", LogSeconds,
                    $"KyAdmin.IsLocalAdmin: returns {admin} - in a world={net != null}, server={server}, server " +
                    $"said={(says.HasValue ? says.Value.ToString() : "<nothing yet>")}, admin list names me={listed}");
            }

            return admin;
        }
    }

    /// <summary>
    ///     True when <paramref name="sender" /> (the peer id of a routed message) is an admin. On the server: the
    ///     server's own game, or a player on its adminlist.txt (the game's own check of the connection, the one that
    ///     counts). On a client: this player (<see cref="IsLocalAdmin" />), or another player whom the admin list the
    ///     server sent names (read the way the server reads it). False outside a world and for unknown peers.
    /// </summary>
    public static bool IsAdmin(long sender)
    {
        ZNet net = ZNet.instance;
        bool admin;
        string why;
        if (net == null)
        {
            admin = false;
            why = "no world";
        }
        else if (sender == ZDOMan.GetSessionID())
        {
            admin = IsLocalAdmin;
            why = "this game";
        }
        else
        {
            admin = net.IsServer() ? IsAdminOnServer(net, sender, out why) : IsAdminInSentList(net, sender, out why);
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyAdmin.IsAdmin." + sender, LogSeconds,
                $"KyAdmin.IsAdmin: sender {sender}, returns {admin} - {why}");
        }

        return admin;
    }

    private static bool IsAdminOnServer(ZNet net, long sender, out string why)
    {
        ZNetPeer peer = net.GetPeer(sender);
        string host = peer == null || peer.m_socket == null ? null : peer.m_socket.GetHostName();
        bool admin = !string.IsNullOrEmpty(host) && net.IsAdmin(host);
        why = host == null ? "no such player" : "player " + host + " (server check)";
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyAdmin.IsAdminOnServer." + sender, LogSeconds, $"KyAdmin.IsAdminOnServer: {admin} - {why}");
        }

        return admin;
    }

    private static bool IsAdminInSentList(ZNet net, long sender, out string why)
    {
        string id = UserIdOf(net, sender);
        bool admin = id != null && KyAdminRules.ListNames(net.GetAdminList(), id);
        why = id == null ? "not in the player list" : "player " + id + " (admin list the server sent)";
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyAdmin.IsAdminInSentList." + sender, LogSeconds,
                $"KyAdmin.IsAdminInSentList: {admin} - {why}");
        }

        return admin;
    }

    /// <summary>The platform id ("Steam_7656...") of the player behind a peer id, from the player list.</summary>
    private static string UserIdOf(ZNet net, long peer)
    {
        string id = null;
        foreach (ZNet.PlayerInfo info in net.GetPlayerList())
        {
            if (info.m_characterID.UserID == peer)
            {
                id = info.m_userInfo.m_id.ToString();
                break;
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyAdmin.UserIdOf." + peer, LogSeconds,
                $"KyAdmin.UserIdOf: peer {peer}, returns {id ?? "<not listed>"}");
        }

        return id;
    }

    /// <summary>
    ///     Called by KydlCore's settings sync when the server tells this player whether it is an admin. Kept for the
    ///     running world only: another world asks again.
    /// </summary>
    internal static bool ServerSays(bool admin)
    {
        _session = ZNet.instance;
        _serverSays = admin;
        ModLog.Info($"KyAdmin: the server says this player is {(admin ? "an admin" : "not an admin")}");
        return admin;
    }

    private static bool ListNamesLocalUser(ZNet net)
    {
        string id = "";
        try
        {
            id = UserInfo.GetLocalUser().UserId.ToString();
        }
        catch (Exception e)
        {
            if (CoreLog.IsOn())
            {
                ModLog.Every("KyAdmin.ListNamesLocalUser.Failed", LogSeconds,
                    $"KyAdmin.ListNamesLocalUser: no local user id ({e.GetType().FullName}: {e.Message})");
            }
        }

        bool named = KyAdminRules.ListNames(net.GetAdminList(), id);

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyAdmin.ListNamesLocalUser", LogSeconds,
                $"KyAdmin.ListNamesLocalUser: returns {named} - user {id}");
        }

        return named;
    }
}
