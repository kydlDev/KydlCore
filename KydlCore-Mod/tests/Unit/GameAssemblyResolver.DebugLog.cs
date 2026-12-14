// GameAssemblyResolver.DebugLog.cs - KydlCore's own debug log (CoreLog) is off outside the game, so every guarded log
// line of the code under test w

using System;
using System.IO;
using System.Reflection;
using KydlCore.Core;

namespace KydlCore.Tests;

/// <summary>
///     KydlCore's own debug log (CoreLog) is off outside the game, so every guarded log line of the code under test
///     would never run. A sink that drops the text switches it on for the whole unit test run: for the CoreLog the
///     tests are compiled with and for the one inside the built DLL that the rule tests reach by reflection.
/// </summary>
public sealed partial class GameAssemblyResolver
{
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

    static partial void DebugLogOn()
    {
        CoreLog.Sink = _ => { };
        CoreLog.DebugOn = () => true;
        if (!File.Exists(TestPaths.ModDll))
        {
            return;
        }

        Type inDll = ModAssembly.Load().GetType("KydlCore.Core.CoreLog", false);
        if (inDll == null || inDll == typeof(CoreLog))
        {
            return;
        }

        inDll.GetProperty("Sink", Any)?.SetValue(null, (Action<string>)(_ => { }), null);
        inDll.GetProperty("DebugOn", Any)?.SetValue(null, (Func<bool>)(() => true), null);
    }
}
