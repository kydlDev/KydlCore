// KeyWatch.cs - KydlCore 1.3.0: lab only, polls a KyKey every frame like a mod's own Update does

using KydlCore.Common;
using UnityEngine;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     KydlCore 1.3.0, lab only: asks one <see cref="KyKey" /> every frame whether it was pressed and counts the
///     presses, the way a mod's own Update loop does. The lab can then press the real key (pressKey) and read the
///     count with the hook kc.keyPresses, because KyKey.Pressed is true on the press frame only. Expected outcome: one
///     press of the key = one count.
/// </summary>
internal sealed class KeyWatch : MonoBehaviour
{
    private static KeyWatch _instance;
    private KyKey _key;

    /// <summary>Presses seen since the last <see cref="Begin" />.</summary>
    internal static int Presses { get; private set; }

    /// <summary>Starts (or restarts) the watch on <paramref name="key" /> with the count at 0.</summary>
    internal static void Begin(KyKey key)
    {
        if (_instance == null)
        {
            var host = new GameObject("KydlCore.KeyWatch");
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<KeyWatch>();
        }

        _instance._key = key;
        Presses = 0;
        ModLog.Verbose($"KeyWatch.Begin: watching {(key == null ? "<none>" : key.Id)}, presses reset to {Presses}");
    }

    private void Update()
    {
        if (_key == null)
        {
            return;
        }

        if (_key.Pressed())
        {
            Presses++;
            ModLog.Verbose($"KeyWatch.Update: {_key.Id} pressed, presses={Presses}");
        }
    }
}
