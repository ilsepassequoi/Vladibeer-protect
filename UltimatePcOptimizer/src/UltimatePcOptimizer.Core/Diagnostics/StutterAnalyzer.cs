namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict de fluidité (micro-saccades) d'une capture de temps d'image.</summary>
public enum StutterVerdict
{
    /// <summary>Pas assez d'images valides pour conclure.</summary>
    Insufficient,

    /// <summary>Fluide : pics isolés très rares.</summary>
    Smooth,

    /// <summary>Quelques micro-saccades occasionnelles.</summary>
    Occasional,

    /// <summary>Micro-saccades fréquentes.</summary>
    Frequent
}

/// <summary>Résultat de <see cref="StutterAnalyzer.Analyze"/>.</summary>
/// <param name="Count">Nombre d'images valides analysées.</param>
/// <param name="MedianFrametimeMs">Temps d'image médian (ms).</param>
/// <param name="SpikeThresholdMs">Seuil au-delà duquel une image compte comme pic (ms).</param>
/// <param name="SpikeCount">Nombre d'images dépassant le seuil.</param>
/// <param name="SpikeRatio">Proportion d'images-pics (0 à 1).</param>
/// <param name="WorstFrametimeMs">Pire temps d'image observé (ms).</param>
/// <param name="Verdict">Insuffisant / Fluide / Occasionnel / Fréquent.</param>
public sealed record StutterReport(
    int Count,
    double MedianFrametimeMs,
    double SpikeThresholdMs,
    int SpikeCount,
    double SpikeRatio,
    double WorstFrametimeMs,
    StutterVerdict Verdict);

/// <summary>
/// Détecte les <b>micro-saccades</b> (stutter / hitching) dans une capture de temps d'image.
/// Mesure distincte des 1 % / 0,1 % lows (qui décrivent des images lentes <i>soutenues</i>) : une
/// micro-saccade est un <b>pic isolé</b>, une image qui dure bien plus que la normale locale. On
/// compte les images dont le temps dépasse <c>spikeFactor</c> × la médiane (par défaut ×2).
///
/// <para>Logique pure et déterministe, calculée sur des données <b>réellement capturées</b> (fiche
/// 03/91). Honnête : c'est une heuristique de fluidité, pas une promesse de FPS ; en dessous d'un
/// minimum d'images le verdict est « insuffisant » plutôt qu'une conclusion hasardeuse. Les valeurs
/// non valides (≤ 0, NaN, infinies) sont ignorées.</para>
/// </summary>
public static class StutterAnalyzer
{
    /// <summary>Au plus cette proportion de pics : capture fluide.</summary>
    public const double SmoothMaxRatio = 0.001;

    /// <summary>Au plus cette proportion de pics : micro-saccades occasionnelles ; au-delà, fréquentes.</summary>
    public const double OccasionalMaxRatio = 0.01;

    /// <summary>Nombre minimum d'images valides pour émettre un verdict.</summary>
    public const int DefaultMinFrames = 100;

    /// <summary>Analyse une série de temps d'image (ms).</summary>
    /// <param name="frametimesMs">Temps d'image en millisecondes.</param>
    /// <param name="spikeFactor">Multiple de la médiane à partir duquel une image est un pic (&gt; 1 ; défaut 2).</param>
    /// <param name="minFrames">Nombre minimum d'images valides pour conclure (défaut 100).</param>
    public static StutterReport Analyze(IReadOnlyList<double> frametimesMs, double spikeFactor = 2.0, int minFrames = DefaultMinFrames)
    {
        ArgumentNullException.ThrowIfNull(frametimesMs);
        if (spikeFactor <= 1.0 || double.IsNaN(spikeFactor) || double.IsInfinity(spikeFactor))
            throw new ArgumentOutOfRangeException(nameof(spikeFactor), "Le facteur de pic doit être strictement supérieur à 1.");
        if (minFrames < 1)
            throw new ArgumentOutOfRangeException(nameof(minFrames), "Le minimum d'images doit être au moins 1.");

        var valid = frametimesMs.Where(ft => ft > 0 && !double.IsNaN(ft) && !double.IsInfinity(ft)).ToList();
        int n = valid.Count;
        if (n == 0)
            return new StutterReport(0, 0, 0, 0, 0, 0, StutterVerdict.Insufficient);

        valid.Sort();
        double median = n % 2 == 1
            ? valid[n / 2]
            : (valid[n / 2 - 1] + valid[n / 2]) / 2.0;

        double threshold = median * spikeFactor;
        int spikes = valid.Count(ft => ft > threshold);
        double ratio = (double)spikes / n;
        double worst = valid[n - 1]; // sorted ascending

        StutterVerdict verdict =
            n < minFrames ? StutterVerdict.Insufficient
            : ratio <= SmoothMaxRatio ? StutterVerdict.Smooth
            : ratio <= OccasionalMaxRatio ? StutterVerdict.Occasional
            : StutterVerdict.Frequent;

        return new StutterReport(
            Count: n,
            MedianFrametimeMs: Math.Round(median, 2),
            SpikeThresholdMs: Math.Round(threshold, 2),
            SpikeCount: spikes,
            SpikeRatio: ratio,
            WorstFrametimeMs: Math.Round(worst, 2),
            Verdict: verdict);
    }
}
