// FlightRing.cs - A fixed-size ring that keeps only the newest items (the flight recorder keeps the last N samples of
// every trac

using System;
using System.Collections.Generic;
using KydlCore.Core;

namespace KydlCore.Features.Diagnostics.Domain;

/// <summary>
///     A fixed-size ring that keeps only the newest items (the flight recorder keeps the last N samples of every
///     tracked object and nothing older). Pure C#: no Unity, no game types, no logging, so it is unit tested. Not
///     thread-safe: the owner locks.
/// </summary>
/// <typeparam name="T">The item type (a sample or a note).</typeparam>
internal sealed class FlightRing<T>
{
    private readonly T[] _items;
    private int _next;

    /// <summary>Creates an empty ring.</summary>
    /// <param name="capacity">How many items it keeps (at least 1).</param>
    internal FlightRing(int capacity)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"FlightRing.FlightRing(capacity={CoreLog.Shown(capacity)})");
        }

        if (capacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "a ring keeps at least one item");
        }

        _items = new T[capacity];
    }

    /// <summary>How many items the ring keeps at most.</summary>
    internal int Capacity => _items.Length;

    /// <summary>How many items it holds now.</summary>
    internal int Count { get; private set; }

    /// <summary>The newest item, or the default value while the ring is empty.</summary>
    internal T Newest => Count == 0 ? default : _items[(_next - 1 + _items.Length) % _items.Length];

    /// <summary>Adds an item; the oldest one is dropped when the ring is full.</summary>
    /// <returns>The count afterwards (never more than <see cref="Capacity" />).</returns>
    internal int Add(T item)
    {
        if (CoreLog.Due("FlightRing.Add", CoreLog.Brief))
        {
            CoreLog.Every("FlightRing.Add", CoreLog.Brief, $"FlightRing.Add(item={CoreLog.Shown(item)})");
        }

        _items[_next] = item;
        _next = (_next + 1) % _items.Length;
        if (Count < _items.Length)
        {
            Count++;
        }

        {
            int add = Count;
            if (CoreLog.Due("FlightRing.Add:52", CoreLog.Brief))
            {
                CoreLog.Every("FlightRing.Add:52", CoreLog.Brief,
                    $"FlightRing.Add: returns {CoreLog.Shown(add)} (line 52)");
            }

            return add;
        }
    }

    /// <summary>
    ///     The items, oldest first, that pass <paramref name="keep" /> (null = all). A copy: changing it changes
    ///     nothing.
    /// </summary>
    internal List<T> Items(Func<T, bool> keep = null)
    {
        if (CoreLog.Due("FlightRing.Items", CoreLog.Brief))
        {
            CoreLog.Every("FlightRing.Items", CoreLog.Brief, $"FlightRing.Items(keep={CoreLog.Shown(keep)})");
        }

        var list = new List<T>(Count);
        for (int i = 0; i < Count; i++)
        {
            T item = _items[(_next - Count + i + _items.Length) % _items.Length];
            if (keep == null || keep(item))
            {
                list.Add(item);
            }
        }

        {
            List<T> itemsResult = list;
            if (CoreLog.Due("FlightRing.Items:69", CoreLog.Brief))
            {
                CoreLog.Every("FlightRing.Items:69", CoreLog.Brief,
                    $"FlightRing.Items: returns {CoreLog.Shown(itemsResult)} (line 69)");
            }

            return itemsResult;
        }
    }
}
