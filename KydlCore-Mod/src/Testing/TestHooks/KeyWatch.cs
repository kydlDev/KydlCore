// KeyWatch.cs - KydlCore 1.3.0: lab only, polls a KyKey every frame like a mod's own Update does

using System;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     KydlCore 1.3.0, lab only: asks one <see cref="KyKey" /> every frame whether it was pressed or is held, the way a
///     mod's own Update loop does, and keeps what it saw. The lab then presses the real key (pressKey) and reads the
///     count and the last frame's answer with its hooks: a lab hook runs outside the frame's Update, where a faked key
///     may not be visible, so the answers are taken here. It also runs one queued action (a door Use) inside Update,
///     the place where the game itself calls <c>Player.Interact</c>.
/// </summary>
internal sealed class KeyWatch : MonoBehaviour
{
    private static KeyWatch _instance;
    private static readonly MethodInfo TakeInput = AccessTools.Method(typeof(Player), "TakeInput");
    private static Action _queued;
    private KyKey _key;

    /// <summary>Presses seen since the last <see cref="Begin" />.</summary>
    internal static int Presses { get; private set; }

    /// <summary>What the last Update saw: "held X, useBlocked Y, takeInput Z".</summary>
    internal static string Seen { get; private set; } = "held False, useBlocked False, takeInput False";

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

        Seen = $"held {_key.Held()}, useBlocked {KyKey.UseBlocked()}, takeInput {TakesInput()}";
        RunQueued();
    }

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

    /// <summary>Runs <paramref name="action" /> in the next Update (replaces one still waiting).</summary>
    internal static void RunInUpdate(Action action)
    {
        _queued = action;
    }

    private static string TakesInput()
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return "no player";
        }

        if ((bool)TakeInput.Invoke(player, null))
        {
            return "True";
        }

        return "False (chat " + (Chat.instance != null && Chat.instance.HasFocus())
                              + ", console " + Console.IsVisible() + ", menu " + Menu.IsVisible()
                              + ", inventory " + InventoryGui.IsVisible() + ", map " + Minimap.IsOpen()
                              + ", store " + StoreGui.IsVisible() + ", pieces " + Hud.IsPieceSelectionVisible()
                              + ", text " + (TextViewer.instance != null && TextViewer.instance.IsVisible())
                              + ", dead " + player.IsDead() + ", teleporting " + player.IsTeleporting() + ")";
    }

    private static void RunQueued()
    {
        Action action = _queued;
        _queued = null;
        action?.Invoke();
    }
}
