// FeatureRegistry.cs - the mod's list of features, started and stopped by their gates.

using System;
using System.Collections.Generic;

namespace KydlCore.Core;

/// <summary>
///     The mod's list of features (MIGRATION_DECISIONS A4). <see cref="Refresh" /> compares each feature's gate with
///     its running state and starts / stops the ones that differ; call it once after Bootstrap and on every config
///     change (ConfigReloader / SettingChanged). A feature that throws in Start / Stop is reported as Failed and stays
///     in its old state; the other features are not affected. Game-free: the trace sink is ModLog.Verbose in game, null
///     in tests.
/// </summary>
public sealed class FeatureRegistry
{
    private const string LogFeatureRegistryFeatureRegistryTraceNone = "FeatureRegistry.FeatureRegistry(): trace=<none>";
    private const string LogFeatureRegistryStopAll = "FeatureRegistry.StopAll()";

    private const bool BrokenGateIsOn = false;
    private const bool ThrownMeansFinished = false;
    private readonly List<IFeature> _features = new();
    private readonly HashSet<string> _running = new(StringComparer.OrdinalIgnoreCase);
    private readonly Action<string> _trace;

    /// A registry without a trace sink (its lines go to the debug log only).
    public FeatureRegistry() : this(null)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose(LogFeatureRegistryFeatureRegistryTraceNone);
        }
    }

    public FeatureRegistry(Action<string> trace)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose($"FeatureRegistry.FeatureRegistry(trace={(trace == null ? "<none>" : "<set>")})");
        }

        _trace = trace;
    }

    public int Count => _features.Count;
    public IReadOnlyList<IFeature> All => _features;

    public bool IsRunning(string id)
    {
        bool running = id != null && _running.Contains(id);
        if (CoreLog.Due("FeatureRegistry.IsRunning", CoreLog.Brief))
        {
            CoreLog.Verbose($"FeatureRegistry.IsRunning (one in 2 s, D-147): id={id ?? "<none>"} -> {running}");
        }

        return running;
    }

    /// Adds a feature (not started yet). Expected outcome: Success with the feature count; Rejected for null or a
    /// duplicate id.
    public OperationResponse<int> Add(IFeature feature)
    {
        if (CoreLog.Due("FeatureRegistry.Add", CoreLog.Brief))
        {
            CoreLog.Every("FeatureRegistry.Add", CoreLog.Brief, $"FeatureRegistry.Add(feature={CoreLog.Shown(feature)})");
        }

        if (feature == null)
        {
            var rejected = OperationResponse<int>.Rejected("null feature");
            if (CoreLog.Due("FeatureRegistry.Add:31", CoreLog.Brief))
            {
                CoreLog.Every("FeatureRegistry.Add:31", CoreLog.Brief,
                    $"FeatureRegistry.Add: returns {CoreLog.Shown(rejected)} (line 31)");
            }

            return rejected;
        }

        if (string.IsNullOrEmpty(feature.Id))
        {
            var add = OperationResponse<int>.Rejected("feature without an id");
            if (CoreLog.Due("FeatureRegistry.Add:32", CoreLog.Brief))
            {
                CoreLog.Every("FeatureRegistry.Add:32", CoreLog.Brief,
                    $"FeatureRegistry.Add: returns {CoreLog.Shown(add)} (line 32)");
            }

            return add;
        }

        foreach (IFeature f in _features)
        {
            if (string.Equals(f.Id, feature.Id, StringComparison.OrdinalIgnoreCase))
            {
                var addResult = OperationResponse<int>.Rejected($"duplicate feature id '{feature.Id}'");
                if (CoreLog.Due("FeatureRegistry.Add:34", CoreLog.Brief))
                {
                    CoreLog.Every("FeatureRegistry.Add:34", CoreLog.Brief,
                        $"FeatureRegistry.Add: returns {CoreLog.Shown(addResult)} (line 34)");
                }

                return addResult;
            }
        }

        _features.Add(feature);
        Trace($"FeatureRegistry: added '{feature.Id}' ({_features.Count} features)");
        {
            var success = OperationResponse<int>.Success(_features.Count);
            if (CoreLog.Due("FeatureRegistry.Add:37", CoreLog.Brief))
            {
                CoreLog.Every("FeatureRegistry.Add:37", CoreLog.Brief,
                    $"FeatureRegistry.Add: returns {CoreLog.Shown(success)} (line 37)");
            }

            return success;
        }
    }

    /// Starts / stops features whose gate changed. Expected outcome: Success with the number of features changed (0 =
    /// nothing to do), Failed when at least one Start / Stop threw or reported it did not finish (the reason names
    /// them).
    public OperationResponse<int> Refresh()
    {
        if (CoreLog.Due("FeatureRegistry.Refresh", CoreLog.Brief))
        {
            CoreLog.Every("FeatureRegistry.Refresh", CoreLog.Brief, $"FeatureRegistry.Refresh(features={_features.Count})");
        }

        int changed = 0;
        string failed = null;
        foreach (IFeature f in _features)
        {
            Switched result = SwitchIfChanged(f);
            if (result == Switched.Changed)
            {
                changed++;
            }
            else if (result == Switched.Failed)
            {
                failed = failed == null ? f.Id : $"{failed}, {f.Id}";
            }
            else
            {
                // gate and running state agree: nothing to do for this feature
            }
        }

        string done = changed == 0 ? "no change" : $"{changed} feature(s) switched";
        OperationResponse<int> response = failed != null
            ? OperationResponse<int>.Failed($"could not switch: {failed}")
            : OperationResponse<int>.Success(changed, done);
        if (CoreLog.Due("FeatureRegistry.Refresh:returns", CoreLog.Brief))
        {
            CoreLog.Every("FeatureRegistry.Refresh:returns", CoreLog.Brief,
                $"FeatureRegistry.Refresh: returns {CoreLog.Shown(response)}");
        }

        return response;
    }

    /// Starts or stops one feature when its gate and its running state differ. Expected outcome: None when they agree,
    /// Changed when it was switched, Failed when Start / Stop threw or did not finish.
    private Switched SwitchIfChanged(IFeature f)
    {
        bool want = SafeGate(f);
        bool running = _running.Contains(f.Id);
        Switched result;
        if (want == running)
        {
            result = Switched.None;
        }
        else if (!Run(f, want))
        {
            result = Switched.Failed;
        }
        else
        {
            if (want)
            {
                _running.Add(f.Id);
            }
            else
            {
                _running.Remove(f.Id);
            }

            Trace($"FeatureRegistry: '{f.Id}' {(want ? "started" : "stopped")}");
            result = Switched.Changed;
        }

        if (CoreLog.Due("FeatureRegistry.SwitchIfChanged", CoreLog.Brief))
        {
            CoreLog.Verbose(
                $"FeatureRegistry.SwitchIfChanged (one in 2 s, D-147): id={f.Id}, want={want}, running={running} " +
                $"-> {result}");
        }

        return result;
    }

    /// Stops every running feature (mod unload). Expected outcome: Success with the number stopped; Failed when one
    /// could not stop.
    public OperationResponse<int> StopAll()
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose(LogFeatureRegistryStopAll);
        }

        int stopped = 0;
        string failed = null;
        foreach (IFeature f in _features)
        {
            if (!_running.Contains(f.Id))
            {
                continue;
            }

            if (!Run(f, false))
            {
                failed = failed == null ? f.Id : $"{failed}, {f.Id}";
                continue;
            }

            _running.Remove(f.Id);
            stopped++;
        }

        if (failed != null)
        {
            var stopAll = OperationResponse<int>.Failed($"could not stop: {failed}");
            if (CoreLog.On)
            {
                CoreLog.Verbose($"FeatureRegistry.StopAll: returns {CoreLog.Shown(stopAll)} (line 75)");
            }

            return stopAll;
        }

        {
            var success = OperationResponse<int>.Success(stopped);
            if (CoreLog.On)
            {
                CoreLog.Verbose($"FeatureRegistry.StopAll: returns {CoreLog.Shown(success)} (line 76)");
            }

            return success;
        }
    }

    private bool SafeGate(IFeature f)
    {
        if (CoreLog.Due("FeatureRegistry.SafeGate", CoreLog.Brief))
        {
            CoreLog.Every("FeatureRegistry.SafeGate", CoreLog.Brief, $"FeatureRegistry.SafeGate(f={CoreLog.Shown(f)})");
        }

        bool on;
        try
        {
            on = f.IsEnabled();
        }
        catch (Exception e) // last resort: a broken gate counts as "off", never takes the other features down
        {
            Trace($"FeatureRegistry: gate of '{f.Id}' threw {e.GetType().Name}: {e.Message} - treated as off");
            on = BrokenGateIsOn;
        }

        {
            bool safeGate = on;
            if (CoreLog.Due("FeatureRegistry.SafeGate:89", CoreLog.Brief))
            {
                CoreLog.Every("FeatureRegistry.SafeGate:89", CoreLog.Brief,
                    $"FeatureRegistry.SafeGate: returns {CoreLog.Shown(safeGate)} (line 89)");
            }

            return safeGate;
        }
    }

    private bool Run(IFeature f, bool start)
    {
        if (CoreLog.Due("FeatureRegistry.Run", CoreLog.Brief))
        {
            CoreLog.Every("FeatureRegistry.Run", CoreLog.Brief,
                $"FeatureRegistry.Run(f={CoreLog.Shown(f)}, start={CoreLog.Shown(start)})");
        }

        bool finished;
        try
        {
            finished = start ? f.Start() : f.Stop();
            if (!finished)
            {
                Trace($"FeatureRegistry: '{f.Id}' {(start ? "Start" : "Stop")} did not finish");
            }
        }
        catch (Exception e) // last resort: report the feature, keep the registry consistent
        {
            Trace($"FeatureRegistry: '{f.Id}' {(start ? "Start" : "Stop")} threw {e.GetType().Name}: {e.Message}");
            finished = ThrownMeansFinished;
        }

        {
            bool run = finished;
            if (CoreLog.Due("FeatureRegistry.Run:106", CoreLog.Brief))
            {
                CoreLog.Every("FeatureRegistry.Run:106", CoreLog.Brief,
                    $"FeatureRegistry.Run: returns {CoreLog.Shown(run)} (line 106)");
            }

            return run;
        }
    }

    private void Trace(string line)
    {
        if (_trace != null)
        {
            _trace(line);
        }
        else if (CoreLog.On)
        {
            // no trace sink given: the line still reaches the debug log
            CoreLog.Verbose($"{line} (no trace sink)");
        }
        else
        {
            // no trace sink and debug logging off: the line is dropped
        }
    }

    /// <summary>
    ///     What <see cref="SwitchIfChanged" /> did with one feature.
    /// </summary>
    private enum Switched
    {
        None,
        Changed,
        Failed
    }
}
