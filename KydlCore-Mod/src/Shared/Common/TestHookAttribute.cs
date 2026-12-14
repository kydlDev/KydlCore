// TestHookAttribute.cs - KydlCore D-084: the attribute DrakesTestLab finds by NAME

using System;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     KydlCore D-084: the attribute DrakesTestLab finds by NAME. The mod does not reference DrakesTestLab; a static
///     method with this attribute becomes a test hook (`{ "do": "hook", "name": " <Name>
///         ", "args": {...} }` in a suite). One copy, in KydlCore.dll; every mod uses it.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class TestHookAttribute : Attribute
{
    private const string LogTestHookAttributeTestHookAttribute14 = "TestHookAttribute.TestHookAttribute:14";
    private const string LogTestHookAttributeTestHookAttribute = "TestHookAttribute.TestHookAttribute";

    public TestHookAttribute(string name)
    {
        ModLog.Every(LogTestHookAttributeTestHookAttribute14, CoreLog.Brief, LogTestHookAttributeTestHookAttribute);
        Name = name;
    }

    public string Name { get; }
}
