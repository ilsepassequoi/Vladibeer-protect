namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Régularité de l'expérience, lue sur l'écart entre moyenne et 1 % low.</summary>
public enum FrameConsistency
{
    /// <summary>Le 1 % low se tient proche de la moyenne : peu de creux.</summary>
    Smooth,
    /// <summary>Quelques creux, rarement gênants.</summary>
    Acceptable,
    /// <summary>Le 1 % low décroche nettement : des à-coups se ressentent.</summary>
    Inconsistent,
    /// <summary>Gros décrochage : l'expérience saccade.</summary>
    VeryInconsistent,
    /// <summary>Données insuffisantes ou incohérentes.</summary>
    Unknown
}

/// <summary>Bilan de régularité + ses mesures.</summary>
public sealed record FrameConsistencyAssessment(
    FrameConsistency Consistency,
    double AverageFps,
    double OnePercentLowFps,
    double LowToAverageRatio,
    string Note);

/// <summary>
/// Interprète PUREMENT l'ÉCART entre la moyenne de FPS et le 1 % low (spec fiches 92–94). Distinct de
/// <see cref="StutterAnalyzer"/> (qui compte les pics isolés sur les images brutes) : ici on raisonne sur
/// les statistiques DÉJÀ calculées (moyenne + 1 % low) et on juge leur RAPPORT — un 1 % low très en
/// dessous de la moyenne trahit une expérience saccadée même quand la moyenne paraît élevée.
///
/// <para>Cette classe RAPPORTE des mesures de FPS (elle ne promet aucun chiffre et n'en invente aucun) :
/// comme <c>FrametimeComparer</c>, elle restitue des valeurs observées, et son conseil pousse vers la
/// RÉGULARITÉ plutôt que vers la moyenne brute. Un 1 % low qui dépasse la moyenne est physiquement
/// impossible → données jugées incohérentes (inconnu), jamais un faux « fluide ».</para>
/// </summary>
public static class FrametimeConsistencyGrader
{
    /// <summary>Rapport 1%low/moyenne au-dessus duquel l'expérience est régulière.</summary>
    public const double SmoothRatio = 0.80;
    /// <summary>Rapport au-dessus duquel la régularité reste correcte.</summary>
    public const double AcceptableRatio = 0.65;
    /// <summary>Rapport au-dessus duquel l'irrégularité reste modérée.</summary>
    public const double InconsistentRatio = 0.50;

    public static FrameConsistencyAssessment Grade(double averageFps, double onePercentLowFps)
    {
        bool invalid =
            averageFps <= 0 || double.IsNaN(averageFps) || double.IsInfinity(averageFps)
            || onePercentLowFps <= 0 || double.IsNaN(onePercentLowFps) || double.IsInfinity(onePercentLowFps)
            || onePercentLowFps > averageFps;

        if (invalid)
            return new FrameConsistencyAssessment(FrameConsistency.Unknown, averageFps, onePercentLowFps, 0,
                "Données insuffisantes ou incohérentes (moyenne et 1 % low attendus > 0, et 1 % low ≤ moyenne) : " +
                "régularité non évaluable.");

        var ratio = Math.Round(onePercentLowFps / averageFps, 3);

        FrameConsistency consistency =
            ratio >= SmoothRatio ? FrameConsistency.Smooth
            : ratio >= AcceptableRatio ? FrameConsistency.Acceptable
            : ratio >= InconsistentRatio ? FrameConsistency.Inconsistent
            : FrameConsistency.VeryInconsistent;

        return new FrameConsistencyAssessment(consistency, averageFps, onePercentLowFps, ratio,
            Note(consistency, ratio));
    }

    private static string Note(FrameConsistency consistency, double ratio) => consistency switch
    {
        FrameConsistency.Smooth =>
            $"Expérience régulière : le 1 % low se tient proche de la moyenne (rapport {ratio:P0}). " +
            "Peu de creux perceptibles.",
        FrameConsistency.Acceptable =>
            $"Régularité correcte : quelques creux sous la moyenne (rapport {ratio:P0}), rarement gênants.",
        FrameConsistency.Inconsistent =>
            $"Irrégulier : le 1 % low décroche de la moyenne (rapport {ratio:P0}) — des à-coups se ressentent " +
            "même si la moyenne paraît élevée. Viser la RÉGULARITÉ (limite d'images, synchro adaptative, " +
            "décharge CPU/GPU) plutôt que la moyenne brute.",
        _ =>
            $"Très irrégulier : gros décrochage du 1 % low (rapport {ratio:P0}) — l'expérience saccade. " +
            "Chercher la cause (saturation CPU/GPU/VRAM, arrière-plan, thermique) avant de regarder la moyenne."
    };
}
