// ConfigSync.Serialization.cs - the config sync  serialization

#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using BepInEx.Configuration;
using KydlCore.Core;
using HarmonyLib;

namespace KydlCore.ServerSync;

public partial class ConfigSync
{
    private static ZPackage ConfigsToPackage(IEnumerable<ConfigEntryBase>? configs = null,
        IEnumerable<CustomSyncedValueBase>? customValues = null, IEnumerable<PackageEntry>? packageEntries = null,
        bool partial = true)
    {
        List<PackageEntry> extra = (packageEntries ?? Array.Empty<PackageEntry>()).ToList();
        List<ConfigEntryBase> configList = (configs ?? Array.Empty<ConfigEntryBase>())
            .Where(config => configData(config)!.SynchronizedConfig).ToList();
        List<CustomSyncedValueBase> customValueList = (customValues ?? Array.Empty<CustomSyncedValueBase>()).ToList();
        ZPackage package = new();
        package.Write(partial ? PARTIAL_CONFIGS : (byte)0);
        package.Write(configList.Count + customValueList.Count + extra.Count);
        foreach (PackageEntry packageEntry in extra)
        {
            AddEntryToPackage(package, packageEntry);
        }

        foreach (CustomSyncedValueBase customValue in customValueList)
        {
            AddEntryToPackage(package, EntryOf(customValue));
        }

        foreach (ConfigEntryBase config in configList)
        {
            AddEntryToPackage(package, EntryOf(config));
        }

        return package;
    }

    private static PackageEntry EntryOf(CustomSyncedValueBase customValue)
    {
        return new PackageEntry
        {
            section = "Internal",
            key = customValue.Identifier,
            type = customValue.Type,
            value = customValue.BoxedValue
        };
    }

    private static PackageEntry EntryOf(ConfigEntryBase config)
    {
        return new PackageEntry
        {
            section = config.Definition.Section,
            key = config.Definition.Key,
            type = configType(config),
            value = config.BoxedValue
        };
    }

    private static void AddEntryToPackage(ZPackage package, PackageEntry entry)
    {
        package.Write(entry.section);
        package.Write(entry.key);
        package.Write(entry.value == null ? "" : GetZPackageTypeString(entry.type));
        AddValueToZPackage(package, entry.value);
    }

    // Every instance field of the type and of its base types, private ones too (AccessTools reads them; the same code
    // runs on both sides of the wire, so the order only has to be stable).
    private static FieldInfo[] InstanceFields(Type type)
    {
        var fields = new List<FieldInfo>();
        for (Type t = type; t != null && t != typeof(object); t = t.BaseType)
        {
            fields.AddRange(AccessTools.GetDeclaredFields(t).Where(f => !f.IsStatic));
        }

        CoreLog.Verbose($"ConfigSync.InstanceFields: {type.Name} has {fields.Count} instance field(s)");
        return fields.ToArray();
    }

    private static string GetZPackageTypeString(Type type)
    {
        return type.AssemblyQualifiedName!;
    }

    private static void AddValueToZPackage(ZPackage package, object? value)
    {
        Type? type = value?.GetType();
        if (value is Enum)
        {
            value = ((IConvertible)value).ToType(Enum.GetUnderlyingType(value.GetType()), CultureInfo.InvariantCulture);
        }
        else if (value is ICollection collection)
        {
            package.Write(collection.Count);
            foreach (object item in collection)
            {
                AddValueToZPackage(package, item);
            }

            return;
        }
        else if (type is { IsValueType: true, IsPrimitive: false })
        {
            FieldInfo[] fields = InstanceFields(type);
            package.Write(fields.Length);
            foreach (FieldInfo field in fields)
            {
                package.Write(GetZPackageTypeString(field.FieldType));
                AddValueToZPackage(package, field.GetValue(value));
            }

            return;
        }
        else
        {
            // no other case needs anything here
        }

        ZRpc.Serialize(new[] { value }, ref package);
    }

    private static object ReadValueWithTypeFromZPackage(ZPackage package, Type type)
    {
        if (type is { IsValueType: true, IsPrimitive: false, IsEnum: false })
        {
            return ReadStruct(package, type);
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>))
        {
            return ReadDictionary(package, type);
        }

        if (type != typeof(List<string>) && type.IsGenericType &&
            typeof(ICollection<>).MakeGenericType(type.GenericTypeArguments[0]) is { } collectionType &&
            collectionType.IsAssignableFrom(type))
        {
            return ReadCollection(package, type, collectionType);
        }

        var param = (ParameterInfo)FormatterServices.GetUninitializedObject(typeof(ParameterInfo));
        AccessTools.DeclaredField(typeof(ParameterInfo), "ClassImpl").SetValue(param, type);
        List<object> data = new();
        ZRpc.Deserialize(new[] { null, param }, package, ref data);
        return data.First();
    }

    private static object ReadStruct(ZPackage package, Type type)
    {
        FieldInfo[] fields = InstanceFields(type);
        int fieldCount = package.ReadInt();
        if (fieldCount != fields.Length)
        {
            throw new InvalidDeserializationTypeException
            {
                received = $"(field count: {fieldCount})",
                expected = $"(field count: {fields.Length})"
            };
        }

        object value = FormatterServices.GetUninitializedObject(type);
        foreach (FieldInfo field in fields)
        {
            string typeName = package.ReadString();
            if (typeName != GetZPackageTypeString(field.FieldType))
            {
                throw new InvalidDeserializationTypeException
                {
                    received = typeName,
                    expected = GetZPackageTypeString(field.FieldType),
                    field = field.Name
                };
            }

            field.SetValue(value, ReadValueWithTypeFromZPackage(package, field.FieldType));
        }

        return value;
    }

    private static object ReadDictionary(ZPackage package, Type type)
    {
        int entriesCount = package.ReadInt();
        var dict = (IDictionary)Activator.CreateInstance(type);
        Type kvType = typeof(KeyValuePair<,>).MakeGenericType(type.GenericTypeArguments);
        FieldInfo keyField = AccessTools.Field(kvType, "key")!;
        FieldInfo valueField = AccessTools.Field(kvType, "value")!;
        for (int i = 0; i < entriesCount; ++i)
        {
            object kv = ReadValueWithTypeFromZPackage(package, kvType);
            dict.Add(keyField.GetValue(kv), valueField.GetValue(kv));
        }

        return dict;
    }

    private static object ReadCollection(ZPackage package, Type type, Type collectionType)
    {
        int entriesCount = package.ReadInt();
        object list = Activator.CreateInstance(type);
        MethodInfo adder = collectionType.GetMethod("Add")!;
        for (int i = 0; i < entriesCount; ++i)
        {
            adder.Invoke(list, new[] { ReadValueWithTypeFromZPackage(package, type.GenericTypeArguments[0]) });
        }

        return list;
    }

    public class InvalidDeserializationTypeException : Exception
    {
        public string expected { get; set; } = null!;
        public string field { get; set; } = "";
        public string received { get; set; } = null!;
    }
}
