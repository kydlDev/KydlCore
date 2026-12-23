using BenchmarkDotNet.Attributes;
using KydlCore.Features.Hub.Domain;
using KydlCore.Features.Items.Domain;

namespace KydlCore.Benchmarks;

/// <summary>
///     Page rebuild decision and KY-Items id rules: no scale axis, so no [Params] (every extra case costs ~20 s).
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class PageAndItemRulesBenchmarks
{
    private string _shown, _next, _guid, _id;

    [GlobalSetup]
    public void Setup()
    {
        _shown = "settings|General|3";
        _next = "settings|General|3";
        _guid = "com.kydldev.WhipItUp";
        _id = "whipitup:flaming-whip";
    }

    [Benchmark]
    public bool PageNeedsRebuild()
    {
        return PageRules.NeedsRebuild(_shown, _next);
    }

    // Runs: loaded object
    [Benchmark]
    public bool IsUserGuid()
    {
        return KyItemRules.IsUserGuid(_guid);
    }

    // Runs: loaded object
    [Benchmark]
    public string ModId()
    {
        return KyItemRules.ModId(_guid);
    }

    // Runs: loaded object
    [Benchmark]
    public bool ValidateId()
    {
        return KyItemRules.ValidateId(_id, _guid).IsSuccess;
    }
}
