namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Conclusion finale, validée, d'une comparaison avant/après de performances.</summary>
public enum ValidatedPerformanceOutcome
{
    /// <summary>Gain réel et mesuré sur des captures comparables.</summary>
    Improved,
    /// <summary>Recul réel et mesuré sur des captures comparables.</summary>
    Regressed,
    /// <summary>Captures comparables, mais l'écart reste dans le bruit : aucun changement affirmable.</summary>
    NoRealChange,
    /// <summary>Au moins une capture est trop courte/variable pour conclure.</summary>
    NotEnoughData,
    /// <summary>Les captures ne sont pas comparables : aucune conclusion de perf n'est permise.</summary>
    NotComparable
}

/// <summary>Résultat validé d'une comparaison avant/après.</summary>
public sealed record ValidatedPerformanceResult(
    ValidatedPerformanceOutcome Outcome,
    bool HasCaveats,
    IReadOnlyList<string> Blockers,
    IReadOnlyList<string> Caveats,
    string Summary);

/// <summary>
/// Compose PUREMENT le portail de comparabilité (<see cref="CaptureComparabilityGate"/>) et la
/// comparaison statistique (<see cref="FrametimeComparer"/>) en UNE conclusion de performances validée
/// (spec fiches 95 « comparaison avant/après », 70 « validation en conditions réelles », 03
/// « performances mesurables »).
///
/// <para><b>Garde-fou d'honnêteté (fiche 00) :</b> <see cref="FrametimeComparer"/> peut annoncer
/// « Gain réel : +X FPS » dès que l'écart des moyennes dépasse le bruit — mais ce chiffre n'a de sens que
/// si les deux captures sont d'abord comparables (même application, pas trop d'images perdues, tailles
/// proches). Si le portail BLOQUE, cette couche REFUSE d'afficher le gain/recul, quelle que soit la
/// conclusion statistique, et renvoie <see cref="ValidatedPerformanceOutcome.NotComparable"/> avec les
/// raisons. Les réserves (déséquilibre de taille, images perdues tolérées) sont conservées et jointes à
/// la conclusion, jamais effacées. Ne mesure rien ; la capture réelle reste côté Windows 🔲.</para>
/// </summary>
public static class ValidatedPerformanceReport
{
    public static ValidatedPerformanceResult Conclude(
        CaptureComparabilityResult comparability, FrametimeComparison comparison)
    {
        ArgumentNullException.ThrowIfNull(comparability);
        ArgumentNullException.ThrowIfNull(comparison);

        // Le portail prime : non comparables ⇒ aucune conclusion de perf, quel que soit le test statistique.
        if (comparability.Verdict == CaptureComparability.NotComparable)
        {
            var reasons = comparability.Blockers.Count > 0
                ? string.Join(" ; ", comparability.Blockers)
                : comparability.Summary;
            return new ValidatedPerformanceResult(
                ValidatedPerformanceOutcome.NotComparable,
                HasCaveats: false,
                comparability.Blockers,
                comparability.Caveats,
                "Comparaison refusée : les captures ne sont pas comparables (" + reasons + "). Aucun gain " +
                "ni recul ne peut être affirmé — relancer des mesures comparables (même jeu, mêmes conditions, " +
                "assez longues).");
        }

        var hasCaveats = comparability.Verdict == CaptureComparability.ComparableWithCaveats
            || comparability.Caveats.Count > 0;

        var outcome = comparison.Verdict switch
        {
            FrametimeVerdict.Improved => ValidatedPerformanceOutcome.Improved,
            FrametimeVerdict.Regressed => ValidatedPerformanceOutcome.Regressed,
            FrametimeVerdict.Inconclusive => ValidatedPerformanceOutcome.NoRealChange,
            _ => ValidatedPerformanceOutcome.NotEnoughData
        };

        var summary = comparison.Explanation;
        if (hasCaveats && comparability.Caveats.Count > 0)
            summary += " À nuancer : " + string.Join(" ; ", comparability.Caveats) + ".";

        return new ValidatedPerformanceResult(
            outcome, hasCaveats, comparability.Blockers, comparability.Caveats, summary);
    }
}
