using UltimatePcOptimizer.Core.Abstractions;

namespace UltimatePcOptimizer.Core.Diagnostics;

public enum AlertSeverity { Info, Warning }

/// <summary>A monitoring alert (spec fiche 97). Message is user-facing, non-alarmist.</summary>
public sealed record MetricAlert(string Message, AlertSeverity Severity);

/// <summary>
/// Raises alerts from a window of live samples (spec fiche 97) — but only on SUSTAINED
/// conditions, never a single spike (fiche 91 "sans alarmisme"). Pure and unit-tested.
/// </summary>
public static class AlertEvaluator
{
    public const double SustainedCpuPercent = 90;
    public const double SustainedFraction = 0.8;
    public const double HighMemoryPercent = 90;
    public const int MinSamples = 10;

    public static IReadOnlyList<MetricAlert> Evaluate(IReadOnlyList<MetricSample> window)
    {
        var alerts = new List<MetricAlert>();
        if (window.Count < MinSamples)
            return alerts; // not enough data to conclude anything — stay quiet

        var cpuHighFraction = (double)window.Count(s => s.CpuPercent >= SustainedCpuPercent) / window.Count;
        if (cpuHighFraction >= SustainedFraction)
            alerts.Add(new MetricAlert(
                $"CPU élevé de façon soutenue (≥ {SustainedCpuPercent:F0} % sur {cpuHighFraction:P0} de la fenêtre). " +
                "Une tâche de fond lourde peut être en cause.",
                AlertSeverity.Warning));

        var latest = window[^1];
        if (latest.MemoryUsedPercent >= HighMemoryPercent)
            alerts.Add(new MetricAlert(
                $"Mémoire presque pleine ({latest.MemoryUsedPercent:F0} %). Fermez des applications en arrière-plan.",
                AlertSeverity.Warning));

        return alerts;
    }
}
