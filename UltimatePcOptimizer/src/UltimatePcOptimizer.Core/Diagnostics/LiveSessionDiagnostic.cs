namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État d'ensemble d'une session de jeu observée.</summary>
public enum SessionHealth
{
    /// <summary>Cadence régulière, rien à corriger.</summary>
    Healthy,
    /// <summary>Régularité correcte mais perfectible.</summary>
    MinorStutter,
    /// <summary>Saccades marquées ressenties.</summary>
    Stuttering,
    /// <summary>Mesures insuffisantes pour juger.</summary>
    Undetermined
}

/// <summary>Bilan d'une session : régularité + goulot + observation combinée.</summary>
public sealed record LiveSessionAssessment(
    SessionHealth Health,
    FrameConsistency Consistency,
    FrameBound Bound,
    string Observation);

/// <summary>
/// Compose la régularité de cadence (<see cref="FrametimeConsistencyGrader"/>, écart moyenne / 1 % low)
/// ET le goulot d'étranglement (<see cref="GpuCpuBoundAnalyzer"/>, utilisation GPU/CPU) en UN bilan de
/// session, dont l'observation explique les saccades PAR le goulot (spec fiches 91–94, étape « preuve des
/// gains sur de vraies sessions »).
///
/// <para><b>Honnêteté (fiche 00) :</b> comme les classes de mesure qu'elle compose, elle RAPPORTE des
/// valeurs observées (cadence en img/s) et ne promet aucun chiffre futur ; les deux sous-verdicts sont
/// conservés tels quels (pas de masquage) ; l'état suit la RÉGULARITÉ ressentie (un 1 % low qui décroche
/// prime sur une moyenne flatteuse), et le goulot sert seulement à EXPLIQUER et orienter, jamais à conclure
/// un gain ; données de cadence incohérentes → indéterminé, jamais un faux « fluide ». N'applique rien.</para>
/// </summary>
public static class LiveSessionDiagnostic
{
    public static LiveSessionAssessment Assess(
        double averageFps,
        double onePercentLowFps,
        double cpuPercent,
        double gpuPercent,
        bool fpsCapActive = false)
    {
        var consistency = FrametimeConsistencyGrader.Grade(averageFps, onePercentLowFps);
        var bound = GpuCpuBoundAnalyzer.Assess(cpuPercent, gpuPercent, fpsCapActive);

        var health = consistency.Consistency switch
        {
            FrameConsistency.Smooth => SessionHealth.Healthy,
            FrameConsistency.Acceptable => SessionHealth.MinorStutter,
            FrameConsistency.Inconsistent => SessionHealth.Stuttering,
            FrameConsistency.VeryInconsistent => SessionHealth.Stuttering,
            _ => SessionHealth.Undetermined
        };

        var observation = Compose(health, consistency, bound.Bound);
        return new LiveSessionAssessment(health, consistency.Consistency, bound.Bound, observation);
    }

    private static string Compose(SessionHealth health, FrameConsistencyAssessment c, FrameBound bound)
    {
        if (health == SessionHealth.Undetermined)
            return "Mesures de cadence insuffisantes ou incohérentes : régularité non évaluable sur cette " +
                   $"session. {BoundHint(bound)}";

        var reading = $"cadence moyenne ~{c.AverageFps:0} img/s, 1 % low ~{c.OnePercentLowFps:0} img/s";

        return health switch
        {
            SessionHealth.Healthy =>
                $"Session fluide ({reading}, soit {c.LowToAverageRatio:0.00} du débit moyen conservé en creux). " +
                $"{BoundHint(bound)} Rien à corriger côté régularité.",
            SessionHealth.MinorStutter =>
                $"Régularité correcte mais perfectible ({reading}). {BoundHint(bound)} " +
                "Si les creux vous gênent, viser la stabilité du 1 % low plutôt que la moyenne.",
            _ =>
                $"Saccades marquées : le 1 % low décroche nettement ({reading}). {BoundHint(bound)} " +
                "Cibler la régularité avant la moyenne."
        };
    }

    private static string BoundHint(FrameBound bound) => bound switch
    {
        FrameBound.GpuBound =>
            "Vous êtes limité par le GPU (situation normale pour le maximum d'images) : pour regagner de la " +
            "marge et stabiliser les creux, baisser les réglages graphiques ou la résolution.",
        FrameBound.CpuBound =>
            "Vous êtes limité par le CPU : fermer les tâches d'arrière-plan et vérifier température/fréquences ; " +
            "la cause tient souvent à un seul thread saturé que le % CPU global masque.",
        FrameBound.FpsCapped =>
            "Une limite de FPS est active : si les à-coups persistent sous la limite, la cause est ailleurs " +
            "(thermique, pagination mémoire, ou réseau pour un jeu en ligne).",
        FrameBound.Underutilized =>
            "Ni le GPU ni le CPU ne sont saturés : suspecter une V-Sync, une limite cachée, un goulot " +
            "mono-thread, ou une contention d'arrière-plan/disque — à investiguer.",
        _ =>
            "Le goulot (GPU/CPU) n'a pas pu être situé faute de mesures d'utilisation valides."
    };
}
