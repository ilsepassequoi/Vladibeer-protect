namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict of a before/after frame-time comparison.</summary>
public enum FrametimeVerdict
{
    /// <summary>At least one capture is too short or too erratic to conclude from (fiche 03).</summary>
    NotEnoughData,
    /// <summary>The difference stays within the measurement noise — no honest claim can be made.</summary>
    Inconclusive,
    /// <summary>Frame time dropped by more than the noise band → more FPS, for real.</summary>
    Improved,
    /// <summary>Frame time rose by more than the noise band → fewer FPS.</summary>
    Regressed
}

/// <summary>
/// Compares two frame-time captures to decide, honestly, whether a change is a real gain
/// or just noise (spec fiches 92–94 and 95 "comparaison avant/après", in service of the
/// "measurable performance" principle of fiche 03).
/// <para>
/// The test is the mean frame time, not the headline FPS, because the mean is what a
/// significance test applies to. The difference of means is judged against the combined
/// <b>standard error of the mean</b> (SEM = stddev / √n) of the two captures: with
/// thousands of frames a small but genuine shift is detectable, while a change smaller
/// than the noise band is reported as <see cref="FrametimeVerdict.Inconclusive"/> rather
/// than sold as an improvement. Pure, deterministic and unit-tested.
/// </para>
/// </summary>
public static class FrametimeComparer
{
    /// <summary>
    /// Compares <paramref name="after"/> against <paramref name="before"/>.
    /// <paramref name="sigma"/> is how many combined standard errors the mean must move to
    /// count as real (default 2 ≈ 95% confidence).
    /// </summary>
    public static FrametimeComparison Compare(FrametimeStats before, FrametimeStats after, double sigma = 2.0)
    {
        if (before is null) throw new ArgumentNullException(nameof(before));
        if (after is null) throw new ArgumentNullException(nameof(after));

        double avgFpsDelta = Math.Round(after.AverageFps - before.AverageFps, 1);
        double onePercentLowDelta = Math.Round(after.OnePercentLowFps - before.OnePercentLowFps, 1);
        double avgFpsPercent = before.AverageFps > 0
            ? Math.Round((after.AverageFps - before.AverageFps) / before.AverageFps * 100.0, 1)
            : 0;

        if (!before.IsConclusive() || !after.IsConclusive())
        {
            return new FrametimeComparison(
                FrametimeVerdict.NotEnoughData, avgFpsDelta, onePercentLowDelta, avgFpsPercent,
                "Capture trop courte ou trop variable pour conclure : relancez une mesure plus longue et plus stable (fiche 03).");
        }

        double meanBefore = before.FrametimeVariability.Mean;
        double meanAfter = after.FrametimeVariability.Mean;
        double semBefore = StandardError(before.FrametimeVariability);
        double semAfter = StandardError(after.FrametimeVariability);
        double combinedError = Math.Sqrt(semBefore * semBefore + semAfter * semAfter);

        double meanDiff = meanBefore - meanAfter; // positive = frame time went down = faster
        bool significant = Math.Abs(meanDiff) > sigma * combinedError;

        if (!significant)
        {
            return new FrametimeComparison(
                FrametimeVerdict.Inconclusive, avgFpsDelta, onePercentLowDelta, avgFpsPercent,
                "Écart dans la marge de variabilité des mesures : aucun gain ni recul ne peut être affirmé honnêtement.");
        }

        if (meanDiff > 0)
        {
            return new FrametimeComparison(
                FrametimeVerdict.Improved, avgFpsDelta, onePercentLowDelta, avgFpsPercent,
                $"Gain réel : temps par image en baisse, soit {avgFpsDelta:+0.0;-0.0} FPS de moyenne ({avgFpsPercent:+0.0;-0.0} %) et {onePercentLowDelta:+0.0;-0.0} FPS sur le 1 % low.");
        }

        return new FrametimeComparison(
            FrametimeVerdict.Regressed, avgFpsDelta, onePercentLowDelta, avgFpsPercent,
            $"Recul réel : temps par image en hausse, soit {avgFpsDelta:+0.0;-0.0} FPS de moyenne ({avgFpsPercent:+0.0;-0.0} %) et {onePercentLowDelta:+0.0;-0.0} FPS sur le 1 % low.");
    }

    /// <summary>Standard error of the mean: stddev / √n. Zero when fewer than two samples.</summary>
    internal static double StandardError(MeasurementStats stats) =>
        stats.Count < 2 ? 0 : stats.StdDev / Math.Sqrt(stats.Count);
}

/// <summary>
/// Result of <see cref="FrametimeComparer.Compare"/>. Deltas are "après − avant" in FPS
/// (positive = more FPS), rounded to one decimal. <see cref="Explanation"/> is a ready-to-show
/// French sentence that never claims a gain the measurement cannot support.
/// </summary>
public sealed record FrametimeComparison(
    FrametimeVerdict Verdict,
    double AverageFpsDelta,
    double OnePercentLowDelta,
    double AverageFpsPercentChange,
    string Explanation);
