namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Tendance thermique sur une fenêtre de mesures dans le temps.</summary>
public enum ThermalTrend
{
    /// <summary>Moins de <see cref="ThermalTrendAnalyzer.MinSamples"/> mesures — pas de verdict.</summary>
    InsufficientData,
    /// <summary>Confortablement sous le point de throttling sur toute la fenêtre.</summary>
    StableCool,
    /// <summary>Quelques pics isolés (chauds ou au throttling), mais l'ensemble reste sain.</summary>
    OccasionalSpikes,
    /// <summary>Durablement proche du throttling, ou tendance nette à la hausse.</summary>
    SustainedHot,
    /// <summary>Throttling répété/soutenu : le composant réduit ses fréquences.</summary>
    Throttling
}

/// <summary>Une mesure de température prise pendant le monitoring continu.</summary>
public sealed record TemperatureSample(DateTimeOffset At, double TempC);

/// <summary>Bilan de tendance thermique sur la fenêtre mesurée.</summary>
public sealed record ThermalTrendSummary(
    ThermalTrend Trend,
    int Samples,
    double MedianTempC,
    double PeakTempC,
    double MinHeadroomC,
    int HotSamples,
    int ThrottlingSamples,
    bool Rising,
    string Note);

/// <summary>
/// Analyseur temporel PUR pour le monitoring thermique (thème refroidissement, section E). Là où
/// <see cref="ThermalHeadroomAssessor"/> juge un INSTANTANÉ, celui-ci regarde une FENÊTRE de mesures et
/// répond à une autre question : la chaleur est-elle un pic passager ou un problème SOUTENU ? Il compte
/// les mesures chaudes (dans la marge du throttling) et au throttling, repère une tendance à la hausse
/// (médiane de la 1ʳᵉ moitié vs 2ᵉ moitié) et rapporte le pic et la marge minimale.
///
/// <para><b>Honnêteté (fiche 00) :</b> la fenêtre décrit la période mesurée — une température dépend de
/// l'ambiant, de la charge et de la précision du capteur ; aucune cause certaine, aucune promesse de
/// FPS. Les actions de refroidissement (dépoussiérage, circulation d'air, pâte thermique) restent
/// manuelles et guidées. La mesure réelle du capteur reste côté Windows 🔲.</para>
/// </summary>
public static class ThermalTrendAnalyzer
{
    /// <summary>Nombre minimal de mesures pour rendre un verdict.</summary>
    public const int MinSamples = 5;
    /// <summary>Proportion de la fenêtre au-delà de laquelle un état (chaud / throttling) est « soutenu ».</summary>
    public const double SustainedRatio = 0.2;
    /// <summary>Hausse de médiane (1ʳᵉ → 2ᵉ moitié, en °C) à partir de laquelle la tendance est « à la hausse ».</summary>
    public const double RiseThresholdC = 5.0;

    public static ThermalTrendSummary Analyze(IEnumerable<TemperatureSample> samples, double throttleTempC)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (throttleTempC <= 0 || double.IsNaN(throttleTempC) || double.IsInfinity(throttleTempC))
            throw new ArgumentOutOfRangeException(nameof(throttleTempC), "Le point de throttling doit être strictement positif.");

        var list = samples.ToList();
        if (list.Any(s => s is null))
            throw new ArgumentException("Aucune mesure ne doit être nulle.", nameof(samples));
        if (list.Any(s => double.IsNaN(s.TempC) || double.IsInfinity(s.TempC)))
            throw new ArgumentOutOfRangeException(nameof(samples), "Chaque température mesurée doit être un nombre fini.");

        var n = list.Count;
        if (n < MinSamples)
            return new ThermalTrendSummary(ThermalTrend.InsufficientData, n, 0, 0, 0, 0, 0, false,
                $"Pas assez de mesures ({n}/{MinSamples}) pour juger une tendance thermique.");

        var temps = list.Select(s => s.TempC).ToList();
        var median = Median(temps);
        var peak = temps.Max();
        var minHeadroom = Math.Round(throttleTempC - peak, 1);

        var throttling = temps.Count(t => t >= throttleTempC);
        var hot = temps.Count(t => t < throttleTempC && throttleTempC - t <= ThermalHeadroomAssessor.HotMarginC);

        // Tendance à la hausse : médiane de la 1ʳᵉ moitié vs 2ᵉ moitié (ordre chronologique fourni).
        var half = n / 2;
        var firstHalf = temps.Take(half).ToList();
        var secondHalf = temps.Skip(n - half).ToList();
        var rising = Median(secondHalf) - Median(firstHalf) >= RiseThresholdC;

        var throttleRatio = (double)throttling / n;
        var hotRatio = (double)hot / n;

        ThermalTrend trend;
        if (throttleRatio >= SustainedRatio) trend = ThermalTrend.Throttling;
        else if (hotRatio >= SustainedRatio || (rising && hot > 0)) trend = ThermalTrend.SustainedHot;
        else if (throttling > 0 || hot > 0) trend = ThermalTrend.OccasionalSpikes;
        else trend = ThermalTrend.StableCool;

        return new ThermalTrendSummary(
            trend, n, median, Math.Round(peak, 1), minHeadroom, hot, throttling, rising,
            Note(trend, rising));
    }

    private static string Note(ThermalTrend trend, bool rising) => trend switch
    {
        ThermalTrend.StableCool =>
            "Température stable et confortable sur la fenêtre. La fenêtre décrit la période mesurée " +
            "(ambiant, charge, précision du capteur) : ce n'est pas un bilan définitif du matériel.",
        ThermalTrend.OccasionalSpikes =>
            "Quelques pics isolés, mais l'ensemble reste sain. Surveiller ; un dépoussiérage et une bonne " +
            "circulation d'air entretiennent la marge. Actions manuelles et guidées.",
        ThermalTrend.SustainedHot =>
            "Chaleur soutenue proche du point de throttling" +
            (rising ? ", avec une tendance à la hausse sur la fenêtre" : "") +
            ". Vérifier l'empoussièrement, la circulation d'air et la pâte thermique — actions manuelles " +
            "et guidées ; l'application ne touche ni aux ventilateurs ni aux limites de puissance.",
        ThermalTrend.Throttling =>
            "Throttling répété sur la fenêtre : le composant réduit ses fréquences pour se protéger, ce qui " +
            "coûte des performances. Dépoussiérage, circulation d'air et pâte thermique à vérifier en " +
            "priorité (actions manuelles et guidées).",
        _ =>
            "Pas assez de mesures pour juger une tendance thermique."
    };

    private static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0) return 0;
        var sorted = values.OrderBy(x => x).ToList();
        var mid = sorted.Count / 2;
        var value = sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
        return Math.Round(value, 1);
    }
}
