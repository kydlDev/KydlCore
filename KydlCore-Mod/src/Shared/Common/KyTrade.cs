// KyTrade.cs - One item a trader sells: the item, which traders, the price, the stack and an optional world key

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.Core;
using KydlCore.ServerSync;

namespace KydlCore.Common;

/// <summary>One item a trader sells: the item, which traders, the price, the stack and an optional world key.</summary>
public sealed class KyTradeItem
{
    /// <summary>The item prefab.</summary>
    public string Item { get; set; } = "";

    /// <summary>Which traders sell it (None = nobody).</summary>
    public KyTrader Traders { get; set; } = KyTrader.Haldor;

    /// <summary>The price in coins.</summary>
    public int Price { get; set; } = 100;

    /// <summary>How many one purchase gives.</summary>
    public int Stack { get; set; } = 1;

    /// <summary>The world key that has to be set before the trader sells it ("" = always).</summary>
    public string RequiredGlobalKey { get; set; } = "";
}

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's ItemManager). Lets a mod put its items into the shop
///     of Haldor, Hildir or the Bog Witch. <see cref="Add" /> in Awake; the trader's list gets the items every time it
///     is built (TradePatches), so a changed setting counts at once.
/// </summary>
public static class KyTrade
{
    private static readonly List<KyTradeItem> All = new();

    /// <summary>Expected outcome: true when the item is kept (false for null or an empty item name).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Add(KyTradeItem item)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool kept = item != null && !string.IsNullOrEmpty(item.Item);
        if (kept)
        {
            All.Add(item);
        }

        ModLog.Verbose(ctx,
            $"KyTrade.Add: '{(item == null ? "<none>" : item.Item)}' kept={kept}, total {All.Count}");
        return kept;
    }

    /// <summary>
    ///     Binds "Trader", "Trader price", "Trader stack" and "Trader required key" in section
    ///     <paramref name="section" /> (the server decides them). Expected outcome: true when bound.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Bind(ConfigFile config, ConfigSync sync, KyTradeItem item, string section)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool bound = config != null && item != null;
        if (bound)
        {
            ConfigEntry<KyTrader> traders = KyNetwork.Share(sync,
                config.Bind(section, "Trader", item.Traders, "Which traders sell it."));
            ConfigEntry<int> price = KyNetwork.Share(sync, config.Bind(section, "Trader price", item.Price,
                new ConfigDescription("The price in coins.", new AcceptableValueRange<int>(0, 100000))));
            ConfigEntry<int> stack = KyNetwork.Share(sync, config.Bind(section, "Trader stack", item.Stack,
                new ConfigDescription("How many one purchase gives.", new AcceptableValueRange<int>(1, 999))));
            ConfigEntry<string> key = KyNetwork.Share(sync, config.Bind(section, "Trader required key",
                item.RequiredGlobalKey, "The world key that has to be set first (empty = always)."));

            void Take()
            {
                ModLog.Verbose("KyTrade.Take: trade settings applied");
                item.Traders = traders.Value;
                item.Price = price.Value;
                item.Stack = stack.Value;
                item.RequiredGlobalKey = key.Value;
            }

            Take();
            traders.SettingChanged += (_, _) => Take();
            price.SettingChanged += (_, _) => Take();
            stack.SettingChanged += (_, _) => Take();
            key.SettingChanged += (_, _) => Take();
        }

        ModLog.Verbose(ctx, $"KyTrade.Bind: section '{section}' - bound={bound}");
        return bound;
    }

    /// <summary>
    ///     The items a trader sells besides the game's own. Expected outcome: the trade entries of
    ///     <paramref name="trader" /> that are open now (their world key, if any, is set).
    /// </summary>
    internal static List<Trader.TradeItem> ItemsFor(KyTrader trader)
    {
        var result = new List<Trader.TradeItem>();
        foreach (KyTradeItem item in All)
        {
            ItemDrop drop = (item.Traders & trader) == 0 || trader == KyTrader.None
                ? null
                : KyPrefabs.Get(item.Item)?.GetComponent<ItemDrop>();
            bool open = drop != null && (string.IsNullOrEmpty(item.RequiredGlobalKey) ||
                                         (ZoneSystem.instance != null &&
                                          ZoneSystem.instance.GetGlobalKey(item.RequiredGlobalKey)));
            if (open)
            {
                result.Add(new Trader.TradeItem
                {
                    m_prefab = drop,
                    m_price = item.Price,
                    m_stack = item.Stack,
                    m_requiredGlobalKey = item.RequiredGlobalKey ?? ""
                });
            }
        }

        ModLog.Verbose($"KyTrade.ItemsFor: {trader} - {result.Count} of {All.Count} item(s) open");
        return result;
    }
}
