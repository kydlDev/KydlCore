// ContributionBook.cs - One accepted contribution: id, owner, prefab name

using System;
using System.Collections.Generic;
using KydlCore.Core;

namespace KydlCore.Features.Items.Domain;

/// <summary>One accepted contribution: id, owner, prefab name.</summary>
internal readonly struct ContributionRecord : IEquatable<ContributionRecord>
{
    internal string Id { get; }
    internal string ModGuid { get; }
    internal string Prefab { get; }

    internal ContributionRecord(string id, string modGuid, string prefab)
    {
        CoreLog.Every("ContributionBook.ContributionRecord:15", CoreLog.Brief, "ContributionBook.ContributionRecord");
        Id = id ?? "";
        ModGuid = modGuid ?? "";
        Prefab = prefab ?? "";
    }

    /// <summary>Value equality (S3898).</summary>
    bool IEquatable<ContributionRecord>.Equals(ContributionRecord other)
    {
        return Equals(Id, other.Id) && Equals(ModGuid, other.ModGuid) && Equals(Prefab, other.Prefab);
    }

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("ContributionRecord.Equals", CoreLog.Brief, "ContributionRecord.Equals()");
        }

        bool result = obj is ContributionRecord other && ((IEquatable<ContributionRecord>)this).Equals(other);

        if (CoreLog.IsOn())
        {
            CoreLog.Every("ContributionRecord.Equals:returns", CoreLog.Brief,
                $"ContributionRecord.Equals: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("ContributionRecord.GetHashCode", CoreLog.Brief, "ContributionRecord.GetHashCode()");
        }

        int result = unchecked(((Id?.GetHashCode() ?? 0) * 397) ^ ((ModGuid?.GetHashCode() ?? 0) * 397) ^
                               (Prefab?.GetHashCode() ?? 0));

        if (CoreLog.IsOn())
        {
            CoreLog.Every("ContributionRecord.GetHashCode:returns", CoreLog.Brief,
                $"ContributionRecord.GetHashCode: returns {CoreLog.Shown(result)}");
        }

        return result;
    }
}

/// <summary>
///     Which contribution ids and prefabs are taken (spec 5: duplicate identifiers are rejected, also across mods). One
///     id per prefab and one prefab per id. Pure: tested in tests/Unit.
/// </summary>
internal sealed class ContributionBook
{
    internal const string NoPrefab = "no prefab";
    private readonly Dictionary<string, ContributionRecord> _byId = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _idByPrefab = new(StringComparer.OrdinalIgnoreCase);

    internal int Count => _byId.Count;

    internal bool Contains(string id)
    {
        CoreLog.Every("ContributionBook.Contains:36", CoreLog.Brief, "ContributionBook.Contains returns");
        return id != null && _byId.ContainsKey(id);
    }

    /// Expected outcome: Success with the new count; Rejected when the id or the prefab is already taken (the reason
    /// names the holder).
    internal OperationResponse<int> Add(ContributionRecord record)
    {
        if (CoreLog.Due("ContributionBook.Add", CoreLog.Brief))
        {
            CoreLog.Every("ContributionBook.Add", CoreLog.Brief,
                $"ContributionBook.Add(record={CoreLog.Shown(record)})");
        }

        if (string.IsNullOrEmpty(record.Prefab))
        {
            var add = OperationResponse<int>.Rejected(NoPrefab);
            if (CoreLog.Due("ContributionBook.Add:33", CoreLog.Brief))
            {
                CoreLog.Every("ContributionBook.Add:33", CoreLog.Brief,
                    $"ContributionBook.Add: returns {CoreLog.Shown(add)} (line 33)");
            }

            return add;
        }

        ContributionRecord holder;
        if (_byId.TryGetValue(record.Id, out holder))
        {
            var addResult =
                OperationResponse<int>.Rejected($"the id '{record.Id}' is already registered by {holder.ModGuid}");
            if (CoreLog.Due("ContributionBook.Add:35", CoreLog.Brief))
            {
                CoreLog.Every("ContributionBook.Add:35", CoreLog.Brief,
                    $"ContributionBook.Add: returns {CoreLog.Shown(addResult)} (line 35)");
            }

            return addResult;
        }

        string otherId;
        if (_idByPrefab.TryGetValue(record.Prefab, out otherId))
        {
            var rejectedResult =
                OperationResponse<int>.Rejected($"the prefab '{record.Prefab}' is already contributed as '{otherId}'");
            if (CoreLog.Due("ContributionBook.Add:37", CoreLog.Brief))
            {
                CoreLog.Every("ContributionBook.Add:37", CoreLog.Brief,
                    $"ContributionBook.Add: returns {CoreLog.Shown(rejectedResult)} (line 37)");
            }

            return rejectedResult;
        }

        _byId[record.Id] = record;
        _idByPrefab[record.Prefab] = record.Id;
        {
            var success = OperationResponse<int>.Success(_byId.Count);
            if (CoreLog.Due("ContributionBook.Add:40", CoreLog.Brief))
            {
                CoreLog.Every("ContributionBook.Add:40", CoreLog.Brief,
                    $"ContributionBook.Add: returns {CoreLog.Shown(success)} (line 40)");
            }

            return success;
        }
    }

    /// Expected outcome: true when the id is not taken any more (also when it never was).
    internal bool Remove(string id)
    {
        if (CoreLog.Due("ContributionBook.Remove", CoreLog.Brief))
        {
            CoreLog.Every("ContributionBook.Remove", CoreLog.Brief, $"ContributionBook.Remove(id={CoreLog.Shown(id)})");
        }

        var
            // assigned up front: a chained out-variable breaks Stryker mutants (Safe Mode)
            r = default(ContributionRecord);
        if (id != null && _byId.TryGetValue(id, out r))
        {
            _byId.Remove(id);
            _idByPrefab.Remove(r.Prefab);
        }

        {
            bool remove = !Contains(id);
            if (CoreLog.Due("ContributionBook.Remove:49", CoreLog.Brief))
            {
                CoreLog.Every("ContributionBook.Remove:49", CoreLog.Brief,
                    $"ContributionBook.Remove: returns {CoreLog.Shown(remove)} (line 49)");
            }

            return remove;
        }
    }

    /// The record of an id (Prefab "" when unknown).
    internal ContributionRecord Find(string id)
    {
        if (CoreLog.Due("ContributionBook.Find", CoreLog.Brief))
        {
            CoreLog.Every("ContributionBook.Find", CoreLog.Brief, $"ContributionBook.Find(id={CoreLog.Shown(id)})");
        }

        var
            // assigned up front: a chained out-variable breaks Stryker mutants (Safe Mode)
            r = default(ContributionRecord);
        {
            ContributionRecord find =
                id != null && _byId.TryGetValue(id, out r) ? r : new ContributionRecord(id, "", "");
            if (CoreLog.Due("ContributionBook.Find:57", CoreLog.Brief))
            {
                CoreLog.Every("ContributionBook.Find:57", CoreLog.Brief,
                    $"ContributionBook.Find: returns {CoreLog.Shown(find)} (line 57)");
            }

            return find;
        }
    }
}
