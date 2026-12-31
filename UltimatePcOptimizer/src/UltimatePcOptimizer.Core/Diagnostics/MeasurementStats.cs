namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Basic statistics over repeated measurements (spec fiche 03): mean, (population)
/// standard deviation and coefficient of variation, with a "stable enough to conclude"
/// test. Lets the tool say honestly when a result is too variable to draw a conclusion.
/// Pure and unit-tested.
/// </summary>
public sealed record MeasurementStats(int Count, double Mean, double StdDev)
{
    /// <summary>Relative dispersion (StdDev / Mean). 0 when the mean is not positive.</summary>
    public double CoefficientOfVariation => Mean <= 0 ? 0 : StdDev / Mean;

    /// <summary>
    /// True when there are too few samples to judge, or the relative dispersion is
    /// within <paramref name="maxCoefficientOfVariation"/> (default 50%).
    /// </summary>
    public bool IsStable(double maxCoefficientOfVariation = 0.5) =>
        Count < 2 || CoefficientOfVariation <= maxCoefficientOfVariation;

    public static MeasurementStats From(IReadOnlyList<double> values)
    {
        if (values.Count == 0) return new MeasurementStats(0, 0, 0);
        double mean = values.Average();
        double variance = values.Sum(v => (v - mean) * (v - mean)) / values.Count;
        return new MeasurementStats(values.Count, mean, Math.Sqrt(variance));
    }
}
