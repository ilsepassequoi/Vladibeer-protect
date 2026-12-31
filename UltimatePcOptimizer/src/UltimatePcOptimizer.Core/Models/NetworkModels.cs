namespace UltimatePcOptimizer.Core.Models;

/// <summary>A measurement target with a human-readable name (spec fiche 03/84: servers identified).</summary>
public sealed record ProbeTarget(string Name, string Host);

/// <summary>Raw result of pinging one target.</summary>
public sealed record PingResult(string Host, int Sent, int Received, IReadOnlyList<double> RttsMs)
{
    public double LossPercent => Sent == 0 ? 0 : 100.0 * (Sent - Received) / Sent;

    public double AverageMs => RttsMs.Count == 0 ? 0 : RttsMs.Average();

    /// <summary>
    /// Jitter as the mean absolute difference between consecutive round-trip times
    /// (a standard, documented definition — fiche 84 asks for a documented method).
    /// </summary>
    public double JitterMs
    {
        get
        {
            if (RttsMs.Count < 2) return 0;
            double sum = 0;
            for (int i = 1; i < RttsMs.Count; i++) sum += Math.Abs(RttsMs[i] - RttsMs[i - 1]);
            return sum / (RttsMs.Count - 1);
        }
    }
}

public sealed record DnsResult(string Host, bool Resolved, double ElapsedMs, int AddressCount);

/// <summary>Bufferbloat grade (spec fiche 85): how much latency rises under load.</summary>
public enum BufferbloatGrade { A, B, C, D, F }

/// <summary>
/// Latency at idle vs under network load, and the resulting grade (spec fiche 85).
/// A large increase under load points to bufferbloat, which hurts gaming far more
/// than a high average ping.
/// </summary>
public sealed record BufferbloatResult(double IdleMs, double LoadedMs, double IncreaseMs, BufferbloatGrade Grade);

/// <summary>
/// A full network diagnostic snapshot (spec fiches 81/84/86). Carries the measured
/// latency/jitter/loss per target and DNS timing, plus the method used, so results
/// are reproducible and honest about their source.
/// </summary>
public sealed record NetworkDiagnostics(
    DateTimeOffset MeasuredAt,
    string Method,
    IReadOnlyList<PingResult> Pings,
    IReadOnlyList<DnsResult> DnsChecks);
