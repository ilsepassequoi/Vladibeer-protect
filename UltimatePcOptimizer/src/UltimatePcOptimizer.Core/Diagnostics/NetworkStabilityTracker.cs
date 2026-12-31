namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Stability verdict over a window of latency samples (spec fiche 90).</summary>
public enum NetworkStability
{
    /// <summary>Fewer than <see cref="NetworkStabilityTracker.MinSamples"/> samples — no verdict.</summary>
    InsufficientData,

    /// <summary>Steady latency, no spikes and no losses.</summary>
    Stable,

    /// <summary>Occasional spikes or losses, but no sustained upward trend.</summary>
    Intermittent,

    /// <summary>A sustained upward trend or a high loss rate over the window.</summary>
    Degrading
}

/// <summary>One latency sample taken during continuous monitoring.</summary>
/// <param name="At">When the sample was taken.</param>
/// <param name="LatencyMs">Round-trip latency in ms (ignored when <paramref name="TimedOut"/> is true).</param>
/// <param name="TimedOut">True when the probe got no reply (a lost sample).</param>
public sealed record LatencySample(DateTimeOffset At, double LatencyMs, bool TimedOut);

/// <summary>
/// Pure time-series analyzer for continuous network monitoring (spec fiche 90 — diagnostic
/// réseau continu). Where <see cref="ConnectionQualityGrader"/> judges a single snapshot, this
/// looks at a <b>window of samples over time</b> and asks whether the link is holding up:
/// <list type="bullet">
///   <item>counts lost samples (timeouts) and the loss rate;</item>
///   <item>counts spikes — samples well above the window's median — using a median, so a single
///   spike never masquerades as a trend;</item>
///   <item>detects a sustained upward trend by comparing the median of the first half of the
///   window with the median of the second half.</item>
/// </list>
///
/// <para>The probing itself (sending the pings on a timer) is a Windows/runtime concern and is
/// marked 🔲; this class only reasons about samples it is handed, so it stays pure and testable.
/// Honesty (fiche 00): a window is a snapshot of the period it covers and is affected by
/// background traffic on the same link — the verdict describes what was measured, it does not
/// promise future stability or diagnose a cause.</para>
/// </summary>
public static class NetworkStabilityTracker
{
    /// <summary>Minimum samples before any verdict other than <see cref="NetworkStability.InsufficientData"/>.</summary>
    public const int MinSamples = 5;

    /// <summary>A non-timed-out sample above this multiple of the window median counts as a spike.</summary>
    public const double SpikeFactor = 2.0;

    /// <summary>At or above this loss rate (percent), the window is treated as <see cref="NetworkStability.Degrading"/>.</summary>
    public const double HighLossPercent = 5.0;

    /// <summary>Second-half median above this multiple of the first-half median signals an upward trend.</summary>
    public const double TrendRatio = 1.5;

    /// <summary>The upward move must also be at least this many ms, so tiny baselines do not trip the trend.</summary>
    public const double TrendMinDeltaMs = 10.0;

    /// <summary>Analyzes a window of <paramref name="samples"/>.</summary>
    /// <param name="samples">The samples to analyze. Must not be null (items must not be null). Order does not matter — they are sorted by time internally.</param>
    public static NetworkStabilitySummary Analyze(IEnumerable<LatencySample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);

        var ordered = samples.OrderBy(s => (s ?? throw new ArgumentException(
            "Les échantillons ne peuvent pas être nuls.", nameof(samples))).At).ToList();

        int n = ordered.Count;
        int timeouts = ordered.Count(s => s.TimedOut);
        double lossPercent = n == 0 ? 0 : (double)timeouts / n * 100.0;

        var good = ordered.Where(s => !s.TimedOut).Select(s => s.LatencyMs).ToList();
        double average = good.Count > 0 ? good.Average() : 0;
        double max = good.Count > 0 ? good.Max() : 0;
        double median = Median(good);

        int spikeCount = median > 0
            ? good.Count(v => v > SpikeFactor * median)
            : 0;

        bool trend = DetectUpwardTrend(ordered);

        NetworkStability verdict;
        if (n < MinSamples)
            verdict = NetworkStability.InsufficientData;
        else if (good.Count == 0)                       // every sample timed out
            verdict = NetworkStability.Degrading;
        else if (trend || lossPercent >= HighLossPercent)
            verdict = NetworkStability.Degrading;
        else if (spikeCount > 0 || timeouts > 0)
            verdict = NetworkStability.Intermittent;
        else
            verdict = NetworkStability.Stable;

        string note = verdict switch
        {
            NetworkStability.InsufficientData =>
                $"Pas assez d'échantillons pour conclure (au moins {MinSamples} requis).",
            NetworkStability.Stable =>
                "Latence stable sur la fenêtre mesurée, sans pic ni perte. Une fenêtre reste un " +
                "instantané de la période couverte et dépend du trafic sur la même ligne.",
            NetworkStability.Intermittent =>
                "Pics ou pertes occasionnels, sans tendance soutenue. Souvent lié au Wi-Fi ou à un " +
                "trafic ponctuel sur la ligne.",
            _ =>
                "Tendance à la hausse ou pertes élevées sur la fenêtre : la liaison se dégrade. " +
                "Vérifiez le Wi-Fi, la saturation de la ligne et le câblage (constat, pas de cause certaine)."
        };

        return new NetworkStabilitySummary(
            verdict, n, timeouts, lossPercent, average, max, median, spikeCount, note);
    }

    private static bool DetectUpwardTrend(IReadOnlyList<LatencySample> ordered)
    {
        var good = ordered.Where(s => !s.TimedOut).Select(s => s.LatencyMs).ToList();
        if (good.Count < 2) return false;

        int half = good.Count / 2;
        var first = good.Take(half).ToList();
        var second = good.Skip(half).ToList();
        if (first.Count == 0 || second.Count == 0) return false;

        double fm = Median(first);
        double sm = Median(second);
        return sm > fm * TrendRatio && (sm - fm) >= TrendMinDeltaMs;
    }

    private static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0) return 0;
        var sorted = values.OrderBy(v => v).ToList();
        int mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
    }
}

/// <summary>Result of <see cref="NetworkStabilityTracker.Analyze"/>.</summary>
/// <param name="Verdict">Stable / Intermittent / Degrading / InsufficientData.</param>
/// <param name="SampleCount">Total samples in the window.</param>
/// <param name="TimeoutCount">Samples that got no reply.</param>
/// <param name="LossPercent">TimeoutCount ÷ SampleCount, as a percentage.</param>
/// <param name="AverageMs">Mean latency over replying samples (0 if none replied).</param>
/// <param name="MaxMs">Highest latency over replying samples.</param>
/// <param name="MedianMs">Median latency over replying samples (the spike baseline).</param>
/// <param name="SpikeCount">Replying samples above <see cref="NetworkStabilityTracker.SpikeFactor"/>× the median.</param>
/// <param name="Note">Honest, user-facing explanation.</param>
public sealed record NetworkStabilitySummary(
    NetworkStability Verdict,
    int SampleCount,
    int TimeoutCount,
    double LossPercent,
    double AverageMs,
    double MaxMs,
    double MedianMs,
    int SpikeCount,
    string Note);
