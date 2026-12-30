namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de réglage de la chaîne de filtres du micro.</summary>
public enum MicFilterChainReadiness
{
    /// <summary>Aucun filtre à revoir : suppression, porte, compresseur et limiteur sont cohérents.</summary>
    ChainWellTuned,
    /// <summary>Au moins un filtre de la chaîne mérite un réglage.</summary>
    FiltersToAdjust
}

/// <summary>Bilan composé de la chaîne de filtres du micro.</summary>
public sealed record MicFilterChainAssessment(
    MicFilterChainReadiness Readiness,
    int FlaggedFilterCount,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les QUATRE filtres standards de la CHAÎNE MICRO dans leur ordre de traitement —
/// SUPPRESSION de bruit (<see cref="MicNoiseSuppressionAdvisor"/>) → PORTE de bruit
/// (<see cref="MicNoiseGateAdvisor"/>) → COMPRESSEUR (<see cref="MicCompressorAdvisor"/>) → LIMITEUR
/// (<see cref="MicLimiterAdvisor"/>) — en UN niveau de réglage lisible + UNE étape prioritaire, pour répondre à
/// « ma voix n'est pas bonne : quel filtre régler d'abord, et dans quel ordre ? » (spec fiche 71 —
/// capture/diffusion + règle de vérité fiche 00).
///
/// <para>L'ORDRE compte : chaque filtre agit sur ce que lui laisse le précédent (la suppression et la porte
/// nettoient AVANT que le compresseur ne remonte le reste ; le limiteur ferme la chaîne). L'étape mise en avant
/// suit cet ordre et reprend MOT POUR MOT le conseil du premier filtre à revoir déjà vérifié ; le résumé
/// n'énumère que des verdicts (filtre « ok » ou « à revoir ») et rappelle l'ordre de la chaîne.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — régler ces filtres améliore la voix pour
/// l'auditeur, pas la cadence du jeu. Rejette les entrées nulles. Ce n'est pas un conseiller (hors garde-fou de
/// catalogue) mais il porte son propre test anti-promesse de FPS (sur l'étape ET le résumé). L'application ne
/// modifie rien et guide.</para>
/// </summary>
public static class MicFilterChainReport
{
    public static MicFilterChainAssessment Evaluate(
        NoiseSuppressionAdvice suppression,
        MicNoiseGateAdvice gate,
        MicCompressorAdvice compressor,
        MicLimiterAdvice limiter)
    {
        ArgumentNullException.ThrowIfNull(suppression);
        ArgumentNullException.ThrowIfNull(gate);
        ArgumentNullException.ThrowIfNull(compressor);
        ArgumentNullException.ThrowIfNull(limiter);

        int flagged =
            (suppression.ChangeSuggested ? 1 : 0) +
            (gate.ChangeSuggested ? 1 : 0) +
            (compressor.ChangeSuggested ? 1 : 0) +
            (limiter.ChangeSuggested ? 1 : 0);

        MicFilterChainReadiness readiness =
            flagged > 0 ? MicFilterChainReadiness.FiltersToAdjust : MicFilterChainReadiness.ChainWellTuned;

        // Ordre de la chaîne : suppression -> porte -> compresseur -> limiteur.
        string step =
            suppression.ChangeSuggested ? suppression.Advice
            : gate.ChangeSuggested ? gate.Advice
            : compressor.ChangeSuggested ? compressor.Advice
            : limiter.ChangeSuggested ? limiter.Advice
            : "Aucun filtre à revoir : la suppression de bruit, la porte, le compresseur et le limiteur sont " +
              "cohérents pour votre voix. Respectez l'ordre de la chaîne (suppression puis porte puis compresseur " +
              "puis limiteur) si vous en ajoutez d'autres. Réglages guidés (filtres audio OBS/Streamlabs), " +
              "réversibles ; l'application ne modifie rien.";

        return new MicFilterChainAssessment(readiness, flagged, step, BuildSummary(suppression, gate, compressor, limiter));
    }

    private static string BuildSummary(
        NoiseSuppressionAdvice suppression,
        MicNoiseGateAdvice gate,
        MicCompressorAdvice compressor,
        MicLimiterAdvice limiter)
    {
        string supLabel = suppression.ChangeSuggested ? "suppression a revoir" : "suppression ok";
        string gateLabel = gate.ChangeSuggested ? "porte a revoir" : "porte ok";
        string compLabel = compressor.ChangeSuggested ? "compresseur a revoir" : "compresseur ok";
        string limLabel = limiter.ChangeSuggested ? "limiteur a revoir" : "limiteur ok";

        string priority =
            suppression.ChangeSuggested ? "Priorite : la suppression de bruit (debut de chaine)."
            : gate.ChangeSuggested ? "Priorite : la porte de bruit."
            : compressor.ChangeSuggested ? "Priorite : le compresseur."
            : limiter.ChangeSuggested ? "Priorite : le limiteur (fin de chaine)."
            : "Chaine de filtres micro coherente.";

        return $"Chaine de filtres micro : {supLabel} \u00b7 {gateLabel} \u00b7 {compLabel} \u00b7 {limLabel}. " +
               $"{priority} Ordre de la chaine : suppression \u2192 porte \u2192 compresseur \u2192 limiteur ; " +
               "qualite de la voix pour l'auditeur, pas de performance.";
    }
}
