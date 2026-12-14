// KyRpc.cs - SHARED (KydlCore 1.2.2, D-183)

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.2.2, D-183). A mod's own network message (a routed RPC with one ZPackage) without touching
///     the game's timing: the mod registers its handler once (from Awake or a feature's Start), KydlCore puts it into
///     every new <c>ZRoutedRpc</c> right after <c>ZNet.Awake</c> (each world session makes a new one;
///     Integrations/Harmony/RpcPatches) and at once when a session is already running. Names are global across mods:
///     prefix them with the mod's name ("MoveIt_MoveRequest"). Sending needs a running session (ZRoutedRpc.instance).
/// </summary>
public static class KyRpc
{
    private static readonly Dictionary<string, Entry> Entries = new();
    private static ZRoutedRpc _registeredIn;
    private static readonly HashSet<string> RegisteredNames = new();

    /// <summary>
    ///     True while a world session runs and this machine is the server (single player and a hosted world count as
    ///     server).
    /// </summary>
    public static bool IsServer => ZNet.instance != null && ZNet.instance.IsServer();

    /// <summary>
    ///     Registers <paramref name="handler" /> (sender peer id, package) under <paramref name="name" />. Expected
    ///     outcome: true when it is known to KydlCore (and registered in the running session, if one runs); false for
    ///     an empty name, no handler, or a name another mod already uses.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Register(string name, Action<long, ZPackage> handler)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool usable = !string.IsNullOrEmpty(name) && handler != null;
        bool taken = usable && Entries.TryGetValue(name, out Entry old) && old.Owner != ctx;
        if (!usable || taken)
        {
            ModLog.Warn(ctx,
                $"KyRpc.Register: '{name}' not registered - name set={!string.IsNullOrEmpty(name)}, handler " +
                $"set={handler != null}, used by another mod={taken}");
            return usable && !taken;
        }

        Entries[name] = new Entry { Handler = handler, Owner = ctx };
        bool live = ZRoutedRpc.instance != null && RegisterIn(ZRoutedRpc.instance, name);
        ModLog.Verbose(ctx,
            $"KyRpc.Register: '{name}' known (total {Entries.Count}), registered in the running session={live}");
        return Entries.ContainsKey(name);
    }

    /// <summary>
    ///     Called after ZNet.Awake: every known message goes into the new session's ZRoutedRpc. Expected outcome: the
    ///     number registered now.
    /// </summary>
    internal static int RegisterAll()
    {
        int done = 0;
        if (ZRoutedRpc.instance != null)
        {
            foreach (string name in Entries.Keys)
            {
                if (RegisterIn(ZRoutedRpc.instance, name))
                {
                    done++;
                }
            }
        }

        ModLog.Verbose(
            $"KyRpc.RegisterAll: {done} of {Entries.Count} message(s) registered (session router " +
            $"present={ZRoutedRpc.instance != null})");
        return done;
    }

    /// <summary>
    ///     Sends to the server (in single player / a hosted world the local game is the server). Expected outcome: true
    ///     when it was handed to the game.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool ToServer(string name, ZPackage package)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool sent = ZRoutedRpc.instance != null && package != null;
        if (sent)
        {
            ZRoutedRpc.instance.InvokeRoutedRPC(name, package);
        }

        ModLog.Verbose(ctx,
            $"KyRpc.ToServer: '{name}' sent={sent} (bytes={(package == null ? 0 : package.Size())}, " +
            $"session={ZRoutedRpc.instance != null})");
        return sent;
    }

    /// <summary>
    ///     Sends to every peer, the sender included. Expected outcome: true when it was handed to the game.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool ToEverybody(string name, ZPackage package)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool sent = ZRoutedRpc.instance != null && package != null;
        if (sent)
        {
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, name, package);
        }

        ModLog.Verbose(ctx,
            $"KyRpc.ToEverybody: '{name}' sent={sent} (bytes={(package == null ? 0 : package.Size())})");
        return sent;
    }

    /// <summary>
    ///     Sends to one peer (its peer id, e.g. the sender of a request). Expected outcome: true when it was handed to
    ///     the game.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool ToPeer(long peer, string name, ZPackage package)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool sent = ZRoutedRpc.instance != null && package != null;
        if (sent)
        {
            ZRoutedRpc.instance.InvokeRoutedRPC(peer, name, package);
        }

        ModLog.Verbose(ctx, $"KyRpc.ToPeer: '{name}' to {peer} sent={sent}");
        return sent;
    }

    /// <summary>
    ///     The game's Register throws for a name it already has: each name goes into one router once. Expected outcome:
    ///     true when it is registered there.
    /// </summary>
    private static bool RegisterIn(ZRoutedRpc router, string name)
    {
        if (!ReferenceEquals(router, _registeredIn))
        {
            _registeredIn = router;
            RegisteredNames.Clear();
        }

        if (RegisteredNames.Contains(name))
        {
            ModLog.Verbose($"KyRpc.RegisterIn: '{name}' already in this session");
            return RegisteredNames.Contains(name);
        }

        Entry entry = Entries[name];
        try
        {
            router.Register<ZPackage>(name, (sender, pkg) => Dispatch(name, entry, sender, pkg));
            RegisteredNames.Add(name);
        }
        catch (ArgumentException e)
        {
            ModLog.Warn(entry.Owner,
                $"KyRpc.RegisterIn: '{name}' refused by the game ({e.GetType().FullName}: {e.Message}) - another mod " +
                $"registered the same name directly; this message is not received");
        }

        ModLog.Verbose(entry.Owner, $"KyRpc.RegisterIn: '{name}' registered={RegisteredNames.Contains(name)}");
        return RegisteredNames.Contains(name);
    }

    /// <summary>
    ///     Runs the mod's handler; a failure is logged with the message name and sender and never reaches the game's
    ///     network loop.
    /// </summary>
    private static void Dispatch(string name, Entry entry, long sender, ZPackage package)
    {
        try
        {
            entry.Handler(sender, package);
        }
        catch (Exception e)
        {
            ModLog.Error(entry.Owner,
                $"KyRpc: handler of '{name}' from {sender} failed ({e.GetType().FullName}: {e.Message}) - the " +
                $"message is dropped\n{e.StackTrace}");
        }

        // mod messages are rare (a request, a reply): no throttle needed
        ModLog.Verbose(entry.Owner, $"KyRpc.Dispatch: '{name}' from {sender} handled");
    }

    private sealed class Entry
    {
        internal Action<long, ZPackage> Handler;
        internal ModContext Owner;
    }
}
