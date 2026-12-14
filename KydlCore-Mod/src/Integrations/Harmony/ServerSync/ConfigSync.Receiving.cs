// ConfigSync.Receiving.cs - the config sync  receiving

#nullable enable

using System;
using KydlCore.Common;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace KydlCore.ServerSync;

public partial class ConfigSync
{
    private const double CacheSeconds = 60;
    private void RPC_FromServerConfigSync(ZRpc rpc, ZPackage package)
    {
        lockedConfigChanged += serverLockedSettingChanged;
        IsSourceOfTruth = false;

        if (HandleConfigSyncRPC(0, package, false))
        {
            InitialSyncDone = true;
        }
    }

    private void RPC_FromOtherClientConfigSync(long sender, ZPackage package)
    {
        HandleConfigSyncRPC(sender, package, true);
    }

    private bool HandleConfigSyncRPC(long sender, ZPackage package, bool clientUpdate)
    {
        try
        {
            if (RefusedByLock())
            {
                return false;
            }

            DropExpiredFragments();

            byte packageFlags = package.ReadByte();

            if ((packageFlags & FRAGMENTED_CONFIG) != 0 &&
                !TryJoinFragments(sender, ref package, ref packageFlags))
            {
                return false;
            }

            SetProcessingServerUpdate(true);

            if ((packageFlags & COMPRESSED_CONFIG) != 0)
            {
                package = Inflate(package, out packageFlags);
            }

            if ((packageFlags & PARTIAL_CONFIGS) == 0)
            {
                resetConfigsFromServer();
            }

            ApplyConfigs(ReadConfigsFromPackage(package), sender, clientUpdate);
            return true;
        }
        finally
        {
            SetProcessingServerUpdate(false);
        }
    }

    private bool RefusedByLock()
    {
        return isServer && IsLocked && SnatchCurrentlyHandlingRPC.currentRpc?.GetSocket()?.GetHostName() is { } client
               && !IsLockExempt(client);
    }

    private static bool IsLockExempt(string client)
    {
        MethodInfo? listContainsId = AccessTools.DeclaredMethod(typeof(ZNet), "ListContainsId");
        var adminList =
            (SyncedList)AccessTools.DeclaredField(typeof(ZNet), "m_adminList").GetValue(ZNet.instance);
        return listContainsId is null
            ? adminList.Contains(client)
            : (bool)listContainsId.Invoke(ZNet.instance, new object[] { adminList, client });
    }

    private void DropExpiredFragments()
    {
        cacheExpirations.RemoveAll(kv =>
        {
            if (kv.Key < KyClock.Now.Ticks)
            {
                configValueCache.Remove(kv.Value);
                return true;
            }

            return false;
        });
    }

    private bool TryJoinFragments(long sender, ref ZPackage package, ref byte packageFlags)
    {
        long uniqueIdentifier = package.ReadLong();
        string cacheKey = sender.ToString() + uniqueIdentifier;
        if (!configValueCache.TryGetValue(cacheKey, out SortedDictionary<int, byte[]> dataFragments))
        {
            dataFragments = new SortedDictionary<int, byte[]>();
            configValueCache[cacheKey] = dataFragments;
            cacheExpirations.Add(new KeyValuePair<long, string>(KyClock.Now.AddSeconds(CacheSeconds).Ticks,
                cacheKey));
        }

        int fragment = package.ReadInt();
        int fragments = package.ReadInt();

        dataFragments.Add(fragment, package.ReadByteArray());

        if (dataFragments.Count < fragments)
        {
            return false;
        }

        configValueCache.Remove(cacheKey);

        package = new ZPackage(dataFragments.Values.SelectMany(a => a).ToArray());
        packageFlags = package.ReadByte();
        return true;
    }

    private static ZPackage Inflate(ZPackage package, out byte packageFlags)
    {
        byte[] data = package.ReadByteArray();

        MemoryStream input = new(data);
        MemoryStream output = new();
        using (DeflateStream deflateStream = new(input, CompressionMode.Decompress))
        {
            deflateStream.CopyTo(output);
        }

        ZPackage inflated = new(output.ToArray());
        packageFlags = inflated.ReadByte();
        return inflated;
    }

    private void ApplyConfigs(ParsedConfigs configs, long sender, bool clientUpdate)
    {
        ApplyConfigValues(configs);
        ApplyCustomValues(configs);

        Debug.Log(
            $"Received {configs.configValues.Count} configs and {configs.customValues.Count} custom values " +
            $"from {(isServer || clientUpdate ? $"client {sender}" : "the server")} for " +
            $"mod {DisplayName ?? Name}");

        if (!isServer)
        {
            serverLockedSettingChanged(this, EventArgs.Empty); // Re-evaluate for intial locking
        }
    }

    private void ApplyConfigValues(ParsedConfigs configs)
    {
        ConfigFile? configFile = null;
        bool originalSaveOnConfigSet = false;
        foreach (KeyValuePair<OwnConfigEntryBase, object?> configKv in configs.configValues)
        {
            if (!isServer && configKv.Key.LocalBaseValue == null)
            {
                configKv.Key.LocalBaseValue = configKv.Key.BaseConfig.BoxedValue;
            }

            if (configFile is null)
            {
                configFile = configKv.Key.BaseConfig.ConfigFile;
                originalSaveOnConfigSet = configFile.SaveOnConfigSet;
                configFile.SaveOnConfigSet = false;
            }

            configKv.Key.BaseConfig.BoxedValue = configKv.Value;
        }

        if (configFile is not null)
        {
            configFile.SaveOnConfigSet = originalSaveOnConfigSet;
            configFile.Save();
        }
    }

    private void ApplyCustomValues(ParsedConfigs configs)
    {
        foreach (KeyValuePair<CustomSyncedValueBase, object?> configKv in configs.customValues)
        {
            if (!isServer)
            {
                configKv.Key.LocalBaseValue ??= configKv.Key.BoxedValue;
            }

            configKv.Key.BoxedValue = configKv.Value;
        }
    }

    private ParsedConfigs ReadConfigsFromPackage(ZPackage package)
    {
        ParsedConfigs configs = new();
        var configMap = allConfigs.Where(c => c.SynchronizedConfig)
            .ToDictionary(c => c.BaseConfig.Definition.Section + "_" + c.BaseConfig.Definition.Key, c => c);

        var customValueMap = allCustomValues.ToDictionary(c => c.Identifier, c => c);

        int valueCount = package.ReadInt();
        for (int i = 0; i < valueCount; ++i)
        {
            string groupName = package.ReadString();
            string configName = package.ReadString();
            string typeName = package.ReadString();

            if (!ReadEntry(package, configs, configMap, customValueMap, (groupName, configName, typeName)))
            {
                return new ParsedConfigs();
            }
        }

        return configs;
    }

    // one entry of the package; false when its type is unknown and the rest of the package must be dropped
    private bool ReadEntry(ZPackage package, ParsedConfigs configs,
        Dictionary<string, OwnConfigEntryBase> configMap, Dictionary<string, CustomSyncedValueBase> customValueMap,
        (string Group, string Name, string TypeName) entry)
    {
        (string groupName, string configName, string typeName) = entry;
        var type = Type.GetType(typeName);
        if (typeName != "" && type == null)
        {
            Debug.LogWarning($"Got invalid type {typeName}, abort reading of received configs");
            return false;
        }

        if (!TryReadValue(package, type, typeName, groupName, configName, out object? value))
        {
            return true;
        }

        if (groupName == "Internal")
        {
            StoreInternal(configs, customValueMap, configName, typeName, value);
        }
        else if (configMap.TryGetValue(groupName + "_" + configName, out OwnConfigEntryBase config))
        {
            StoreConfig(configs, config, groupName, configName, typeName, value);
        }
        else
        {
            Debug.LogWarning(
                $"Received unknown config entry {configName} in section {groupName} for " +
                $"mod {DisplayName ?? Name}. This may happen if client and server versions of the mod do " +
                $"not match.");
        }

        return true;
    }

    private bool TryReadValue(ZPackage package, Type? type, string typeName, string groupName, string configName,
        out object? value)
    {
        try
        {
            value = typeName == "" ? null : ReadValueWithTypeFromZPackage(package, type!);
            return true;
        }
        catch (InvalidDeserializationTypeException e)
        {
            Debug.LogWarning(
                $"Got unexpected struct internal type {e.received} for field {e.field} struct {typeName} " +
                $"for {configName} in section {groupName} for mod {DisplayName ?? Name}, " +
                $"expecting {e.expected}");
            value = null;
            return false;
        }
    }

    private static bool TypeMatches(Type expected, string typeName)
    {
        return (typeName == "" && (!expected.IsValueType || Nullable.GetUnderlyingType(expected) != null)) ||
               GetZPackageTypeString(expected) == typeName;
    }

    private void StoreInternal(ParsedConfigs configs, Dictionary<string, CustomSyncedValueBase> customValueMap,
        string configName, string typeName, object? value)
    {
        if (configName == "serverversion")
        {
            WarnIfVersionDiffers(value);
        }
        else if (configName == "lockexempt" && value is bool exempt)
        {
            SetLockExempt(exempt);
        }
        else if (configName != "lockexempt" && customValueMap.TryGetValue(configName, out CustomSyncedValueBase config))
        {
            StoreCustom(configs, config, configName, typeName, value);
        }
        else
        {
            // no other case needs anything here
        }
    }

    private void WarnIfVersionDiffers(object? value)
    {
        if (value?.ToString() != CurrentVersion)
        {
            Debug.LogWarning(
                $"Received server version is not equal: server version " +
                $"= {value?.ToString() ?? "null"}; local version = {CurrentVersion ?? "unknown"}");
        }
    }

    private void StoreCustom(ParsedConfigs configs, CustomSyncedValueBase config, string configName,
        string typeName, object? value)
    {
        if (TypeMatches(config.Type, typeName))
        {
            configs.customValues[config] = value;
        }
        else
        {
            Debug.LogWarning(
                $"Got unexpected type {typeName} for internal value {configName} for " +
                $"mod {DisplayName ?? Name}, expecting {config.Type.AssemblyQualifiedName}");
        }
    }

    private void StoreConfig(ParsedConfigs configs, OwnConfigEntryBase config, string groupName, string configName,
        string typeName, object? value)
    {
        Type expectedType = configType(config.BaseConfig);
        if (TypeMatches(expectedType, typeName))
        {
            configs.configValues[config] = value;
        }
        else
        {
            Debug.LogWarning(
                $"Got unexpected type {typeName} for {configName} in section {groupName} for " +
                $"mod {DisplayName ?? Name}, expecting {expectedType.AssemblyQualifiedName}");
        }
    }

    private class ParsedConfigs
    {
        public readonly Dictionary<OwnConfigEntryBase, object?> configValues = new();
        public readonly Dictionary<CustomSyncedValueBase, object?> customValues = new();
    }
}
