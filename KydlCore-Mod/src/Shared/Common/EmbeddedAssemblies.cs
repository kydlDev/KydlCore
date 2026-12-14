// EmbeddedAssemblies.cs - loads the libraries that are embedded into KydlCore.dll (one file for the mod)

using System;
using System.IO;
using System.Reflection;

namespace KydlCore.Common;

/// <summary>
///     KydlCore 1.3.0. A library that KydlCore needs (Microsoft.Bcl.TimeProvider) is compiled against as a NuGet package
///     and its DLL is stored inside KydlCore.dll, so the mod stays one file. This class hands that DLL to the runtime
///     when it asks for it. Expected outcome: after <see cref="Register" /> the runtime finds the embedded libraries.
/// </summary>
internal static class EmbeddedAssemblies
{
    private const string LogEmbeddedAssembliesRegisterAlreadyRegisteredReturns = "EmbeddedAssemblies.Register: already registered, returns false";
    private const string LogEmbeddedAssembliesRegisterRegisteredReturnsTrue = "EmbeddedAssemblies.Register: registered, returns true";

    private const string ResourcePrefix = "KydlCore.Embedded.";
    private static readonly object Gate = new();
    private static bool _registered;

    /// <summary>Starts answering the runtime's search for the embedded libraries. Expected outcome: true on the first call only.</summary>
    internal static bool Register()
    {
        lock (Gate)
        {
            if (_registered)
            {
                ModLog.Verbose(LogEmbeddedAssembliesRegisterAlreadyRegisteredReturns);
                return false;
            }

            AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
            _registered = true;
        }

        ModLog.Verbose(LogEmbeddedAssembliesRegisterRegisteredReturnsTrue);
        return true;
    }

    private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name;
        Assembly self = typeof(EmbeddedAssemblies).Assembly;
        Assembly loaded = null;
        using (Stream stream = self.GetManifestResourceStream(ResourcePrefix + name + ".dll"))
        {
            if (stream != null)
            {
                var bytes = new byte[stream.Length];
                int read = 0;
                while (read < bytes.Length)
                {
                    int got = stream.Read(bytes, read, bytes.Length - read);
                    if (got <= 0)
                    {
                        break;
                    }

                    read += got;
                }

                loaded = Assembly.Load(bytes);
            }
        }

        ModLog.Verbose($"EmbeddedAssemblies.OnAssemblyResolve: '{name}' returns {(loaded == null ? "null (not embedded)" : loaded.FullName)}");
        return loaded;
    }
}
