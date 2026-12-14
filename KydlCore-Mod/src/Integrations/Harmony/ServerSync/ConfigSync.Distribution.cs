// ConfigSync.Distribution.cs - the config sync  distribution

#nullable enable

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using CompressionLevel = System.IO.Compression.CompressionLevel;

namespace KydlCore.ServerSync;

public partial class ConfigSync
{
    private static long packageCounter;

    private const int MaximumSendQueueSize = 20000;

    private static IEnumerable<bool> WaitForQueue(ZNetPeer peer)
    {
        float timeout = Time.time + 30;
        while (peer.m_socket.GetSendQueueSize() > MaximumSendQueueSize)
        {
            if (Time.time > timeout)
            {
                Debug.Log($"Disconnecting {peer.m_uid} after 30 seconds config sending timeout");
                peer.m_rpc.Invoke("Error", ZNet.ConnectionStatus.ErrorConnectFailed);
                ZNet.instance.Disconnect(peer);
                yield break;
            }

            yield return false;
        }
    }

    private void SendPackage(ZRoutedRpc rpc, ZNetPeer peer, ZPackage pkg)
    {
        string method = Name + " ConfigSync";
        if (isServer)
        {
            peer.m_rpc.Invoke(method, pkg);
        }
        else
        {
            rpc.InvokeRoutedRPC(peer.m_server ? 0 : peer.m_uid, method, pkg);
        }
    }

    private IEnumerable<bool> SendFragments(ZRoutedRpc rpc, ZNetPeer peer, byte[] data, int packageSliceSize)
    {
        int fragments = (int)(1 + (data.LongLength - 1) / packageSliceSize);
        long packageIdentifier = NextPackageId();
        for (int fragment = 0; fragment < fragments; ++fragment)
        {
            foreach (bool wait in WaitForQueue(peer))
            {
                yield return wait;
            }

            if (!peer.m_socket.IsConnected())
            {
                yield break;
            }

            ZPackage fragmentedPackage = new();
            fragmentedPackage.Write(FRAGMENTED_CONFIG);
            fragmentedPackage.Write(packageIdentifier);
            fragmentedPackage.Write(fragment);
            fragmentedPackage.Write(fragments);
            fragmentedPackage.Write(data.Skip(packageSliceSize * fragment).Take(packageSliceSize).ToArray());
            SendPackage(rpc, peer, fragmentedPackage);

            if (fragment != fragments - 1)
            {
                yield return true;
            }
        }
    }

    private IEnumerator<bool> distributeConfigToPeers(ZNetPeer peer, ZPackage package)
    {
        if (ZRoutedRpc.instance is not { } rpc)
        {
            yield break;
        }

        const int packageSliceSize = 250000;

        if (package.GetArray() is { LongLength: > packageSliceSize } data)
        {
            foreach (bool step in SendFragments(rpc, peer, data, packageSliceSize))
            {
                yield return step;
            }
        }
        else
        {
            foreach (bool wait in WaitForQueue(peer))
            {
                yield return wait;
            }

            SendPackage(rpc, peer, package);
        }
    }

    private IEnumerator sendZPackage(long target, ZPackage package)
    {
        if (!ZNet.instance)
        {
            return Enumerable.Empty<object>().GetEnumerator();
        }

        var peers = (List<ZNetPeer>)AccessTools.DeclaredField(typeof(ZRoutedRpc), "m_peers")
            .GetValue(ZRoutedRpc.instance);
        if (target != ZRoutedRpc.Everybody)
        {
            peers = peers.Where(p => p.m_uid == target).ToList();
        }

        return sendZPackage(peers, package);
    }

    private IEnumerator sendZPackage(List<ZNetPeer> peers, ZPackage package)
    {
        if (!ZNet.instance)
        {
            yield break;
        }

        const int compressMinSize = 10000;

        if (package.GetArray() is { LongLength: > compressMinSize } rawData)
        {
            ZPackage compressedPackage = new();
            compressedPackage.Write(COMPRESSED_CONFIG);
            MemoryStream output = new();
            using (DeflateStream deflateStream = new(output, CompressionLevel.Optimal))
            {
                deflateStream.Write(rawData, 0, rawData.Length);
            }

            compressedPackage.Write(output.ToArray());
            package = compressedPackage;
        }

        var writers = peers.Where(peer => peer.IsReady()).Select(p => distributeConfigToPeers(p, package)).ToList();
        writers.RemoveAll(writer => !writer.MoveNext());
        while (writers.Count > 0)
        {
            yield return null;
            writers.RemoveAll(writer => !writer.MoveNext());
        }
    }
}
