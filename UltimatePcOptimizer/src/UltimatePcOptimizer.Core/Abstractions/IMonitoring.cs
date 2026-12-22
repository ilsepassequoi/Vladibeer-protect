using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Abstractions;

/// <summary>One live metrics sample (spec fiche 91). Values are percentages / bytes.</summary>
public sealed record MetricSample(
    DateTimeOffset At,
    double CpuPercent,
    double MemoryUsedPercent,
    long MemoryUsedBytes);

/// <summary>
/// Samples live system metrics (spec fiche 91). Behind an interface so the monitoring
/// view model and its history logic are testable without Windows performance counters.
/// </summary>
public interface IMetricsSampler
{
    /// <summary>Takes one sample now. Cheap; safe to call on a timer.</summary>
    MetricSample Sample();
}

/// <summary>Outcome of trying to create a Windows restore point (spec fiche 100).</summary>
public sealed record RestorePointResult(bool Created, string Message);

/// <summary>
/// Creates a Windows System Restore point before a batch of changes (spec fiche 100).
/// Best-effort: System Restore may be disabled; the caller proceeds but says so.
/// </summary>
public interface ISystemRestore
{
    Task<RestorePointResult> CreateAsync(string description, CancellationToken ct = default);
}
