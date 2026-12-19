namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Frame-time statistics used to prove a gain is real (spec fiches 92–94, in service of
/// the "measurable performance" principle of fiche 03).
/// <para>
/// Capturing the per-frame render times requires a Windows capture source
/// (PresentMon / ETW) which is <b>not</b> provided here — honestly reported as "à venir"
/// in the UI (fiche 00). This class only turns an <i>already captured</i> series of frame
/// times into the standard metrics reviewers use, so a before/after comparison is
/// reproducible and the conclusion is honest.
/// </para>
/// <para>
/// All results are pure and deterministic. Definitions used:
/// <list type="bullet">
///   <item><b>Average FPS</b> = 1000 / mean(frametime), i.e. total frames over total
///   time — not the mean of per-frame FPS (the two differ; this is the reviewer
///   convention).</item>
///   <item><b>Percentile low</b> (P1 = 1% low, P0.1 = 0.1% low): nearest-rank percentile
///   of the per-frame FPS distribution (sorted ascending). P1 is the FPS value such that
///   roughly 1% of frames are at or below it.</item>
///   <item><b>Average-of-worst low</b>: mean frametime of the slowest fraction of frames
///   (e.g. the slowest 1%), converted to FPS. This is the "true" 1% low used by tools
///   such as CapFrameX.</item>
///   <item><b>Frametime variability</b>: coefficient of variation of the frame times,
///   reused from <see cref="MeasurementStats"/> to say honestly when a capture is too
///   erratic to conclude from (fiche 03).</item>
/// </list>
/// </para>
/// </summary>
public static class FrametimeAnalyzer
{
    /// <summary>
    /// Builds the frame-time statistics from a captured series of per-frame render times.
    /// Non-positive frame times are invalid captures and are ignored. Returns an all-zero
    /// result (with <see cref="FrametimeStats.Count"/> = 0) when no valid frame remains.
    /// </summary>
    /// <param name="frametimesMs">Per-frame render times in milliseconds, in capture order.</param>
    public static FrametimeStats Analyze(IReadOnlyList<double> frametimesMs)
    {
        if (frametimesMs is null) throw new ArgumentNullException(nameof(frametimesMs));

        // Keep only valid (positive, finite) frame times; a 0 ms or negative sample is a
        // broken capture and would yield an infinite FPS.
        var valid = frametimesMs
            .Where(ft => ft > 0 && !double.IsNaN(ft) && !double.IsInfinity(ft))
            .ToList();

        if (valid.Count == 0)
            return new FrametimeStats(0, 0, 0, 0, 0, 0, 0, 0, new MeasurementStats(0, 0, 0));

        double meanFrametime = valid.Average();
        double averageFps = 1000.0 / meanFrametime;

        double maxFrametime = valid.Max();
        double minFrametime = valid.Min();
        double minFps = 1000.0 / maxFrametime;   // slowest frame → lowest FPS
        double maxFps = 1000.0 / minFrametime;   // fastest frame → highest FPS

        // Per-frame FPS, ascending, for the percentile lows.
        var fpsAscending = valid.Select(ft => 1000.0 / ft).OrderBy(v => v).ToList();
        double onePercentLow = PercentileNearestRank(fpsAscending, 1.0);
        double pointOnePercentLow = PercentileNearestRank(fpsAscending, 0.1);

        // Average of the slowest 1% of frames (largest frametimes).
        double onePercentLowAverage = AverageOfWorstFps(valid, 0.01);

        var variability = MeasurementStats.From(valid);

        return new FrametimeStats(
            Count: valid.Count,
            MeanFrametimeMs: Math.Round(meanFrametime, 2),
            AverageFps: Math.Round(averageFps, 1),
            MinFps: Math.Round(minFps, 1),
            MaxFps: Math.Round(maxFps, 1),
            OnePercentLowFps: Math.Round(onePercentLow, 1),
            PointOnePercentLowFps: Math.Round(pointOnePercentLow, 1),
            OnePercentLowAverageFps: Math.Round(onePercentLowAverage, 1),
            FrametimeVariability: variability);
    }

    /// <summary>
    /// Nearest-rank percentile over an ascending-sorted list. <paramref name="percentile"/>
    /// is in percent (0–100). Rank = ceil(p/100 · N), clamped to [1, N].
    /// </summary>
    internal static double PercentileNearestRank(IReadOnlyList<double> sortedAscending, double percentile)
    {
        int n = sortedAscending.Count;
        if (n == 0) return 0;
        int rank = (int)Math.Ceiling(percentile / 100.0 * n);
        if (rank < 1) rank = 1;
        if (rank > n) rank = n;
        return sortedAscending[rank - 1];
    }

    /// <summary>
    /// Mean FPS of the slowest <paramref name="fraction"/> of frames (by frametime),
    /// converted from their mean frametime. At least one frame is always taken.
    /// </summary>
    internal static double AverageOfWorstFps(IReadOnlyList<double> frametimesMs, double fraction)
    {
        int n = frametimesMs.Count;
        if (n == 0) return 0;
        int k = (int)Math.Ceiling(fraction * n);
        if (k < 1) k = 1;
        if (k > n) k = n;
        double worstMean = frametimesMs
            .OrderByDescending(ft => ft) // largest frametimes = slowest frames
            .Take(k)
            .Average();
        return 1000.0 / worstMean;
    }
}

/// <summary>
/// Result of <see cref="FrametimeAnalyzer.Analyze"/>. All FPS values are rounded to one
/// decimal and frametimes to two, so a stored before/after comparison is reproducible.
/// </summary>
public sealed record FrametimeStats(
    int Count,
    double MeanFrametimeMs,
    double AverageFps,
    double MinFps,
    double MaxFps,
    double OnePercentLowFps,
    double PointOnePercentLowFps,
    double OnePercentLowAverageFps,
    MeasurementStats FrametimeVariability)
{
    /// <summary>
    /// True only when there are enough frames and the capture is steady enough to draw a
    /// conclusion from (fiche 03). Defaults: at least 1000 frames (~a few seconds of play)
    /// and a frametime coefficient of variation within <paramref name="maxCoefficientOfVariation"/>.
    /// Below this, the UI must say the result is "trop variable pour conclure".
    /// </summary>
    public bool IsConclusive(int minFrames = 1000, double maxCoefficientOfVariation = 0.5) =>
        Count >= minFrames && FrametimeVariability.IsStable(maxCoefficientOfVariation);
}
