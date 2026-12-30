namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État global de la chaîne d'entrée clavier pour le jeu compétitif.</summary>
public enum KeyboardInputReadiness
{
    /// <summary>Aucun réglage clavier à revoir : scrutation, anti-ghosting et actionnement cohérents.</summary>
    InputChainReady,
    /// <summary>Au moins un réglage clavier mérite une correction.</summary>
    SettingsToAdjust
}

/// <summary>Bilan composé de la chaîne d'entrée clavier.</summary>
public sealed record KeyboardInputAssessment(
    KeyboardInputReadiness Readiness,
    int FlaggedSettingCount,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les trois leviers d'ENTRÉE CLAVIER — TAUX DE SCRUTATION
/// (<see cref="KeyboardPollingAdvisor"/>) → ANTI-GHOSTING / rollover (<see cref="KeyboardRolloverAdvisor"/>) →
/// POINT D'ACTIONNEMENT / Rapid Trigger (<see cref="KeyboardActuationAdvisor"/>) — en UN état de chaîne d'entrée
/// lisible + UNE étape prioritaire, pour répondre à « mon clavier est-il bien réglé pour le compétitif, et que
/// corriger d'abord ? » (spec fiches entrée/périphériques + règle de vérité fiche 00).
///
/// <para>C'est le pendant CLAVIER de <see cref="InputLatencyReport"/> (qui, lui, synthétise la chaîne SOURIS).
/// L'ordre affiché va du plus universel au plus spécifique : la scrutation (latence qui concerne tout le monde)
/// d'abord, puis l'anti-ghosting (une touche perdue est une faute d'entrée), enfin l'actionnement (réglage fin,
/// réservé aux claviers à effet Hall). L'étape mise en avant suit cet ordre et reprend MOT POUR MOT le conseil
/// du premier levier à revoir déjà vérifié ; le résumé n'énumère que des verdicts.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — tout est cadré en LATENCE et FIABILITÉ de
/// l'entrée, pas en images par seconde. Rejette les entrées nulles. Ce n'est pas un conseiller (hors garde-fou
/// de catalogue) mais il porte son propre test anti-promesse de FPS (sur l'étape ET le résumé). Chaque action
/// reste GUIDÉE (logiciel du clavier / firmware) ; l'application ne modifie rien.</para>
/// </summary>
public static class KeyboardInputReport
{
    public static KeyboardInputAssessment Evaluate(
        KeyboardPollingAdvice polling,
        KeyboardRolloverAdvice rollover,
        KeyboardActuationAdvice actuation)
    {
        ArgumentNullException.ThrowIfNull(polling);
        ArgumentNullException.ThrowIfNull(rollover);
        ArgumentNullException.ThrowIfNull(actuation);

        int flagged =
            (polling.ChangeSuggested ? 1 : 0) +
            (rollover.ChangeSuggested ? 1 : 0) +
            (actuation.ChangeSuggested ? 1 : 0);

        KeyboardInputReadiness readiness =
            flagged > 0 ? KeyboardInputReadiness.SettingsToAdjust : KeyboardInputReadiness.InputChainReady;

        // Ordre d'urgence : scrutation -> anti-ghosting -> actionnement.
        string step =
            polling.ChangeSuggested ? polling.Advice
            : rollover.ChangeSuggested ? rollover.Advice
            : actuation.ChangeSuggested ? actuation.Advice
            : "Aucun réglage clavier à revoir : le taux de scrutation, l'anti-ghosting et le point " +
              "d'actionnement sont cohérents pour le compétitif. Réglages guidés (logiciel du clavier / " +
              "firmware), réversibles ; l'application ne modifie rien.";

        return new KeyboardInputAssessment(readiness, flagged, step, BuildSummary(polling, rollover, actuation));
    }

    private static string BuildSummary(
        KeyboardPollingAdvice polling,
        KeyboardRolloverAdvice rollover,
        KeyboardActuationAdvice actuation)
    {
        string pollLabel = polling.Verdict == KeyboardPollingVerdict.Unknown ? "scrutation n/a"
            : polling.ChangeSuggested ? "scrutation a revoir" : "scrutation ok";

        string rollLabel = rollover.ChangeSuggested ? "anti-ghosting a revoir" : "anti-ghosting ok";

        string actLabel = actuation.Verdict == KeyboardActuationVerdict.NotHallEffectNothingToTune ? "actionnement n/a"
            : actuation.ChangeSuggested ? "actionnement a revoir" : "actionnement ok";

        string priority =
            polling.ChangeSuggested ? "Priorite : le taux de scrutation (latence)."
            : rollover.ChangeSuggested ? "Priorite : l'anti-ghosting (touches perdues)."
            : actuation.ChangeSuggested ? "Priorite : le point d'actionnement (reglage fin)."
            : "Chaine d'entree clavier coherente.";

        return $"Chaine d'entree clavier : {pollLabel} \u00b7 {rollLabel} \u00b7 {actLabel}. {priority} " +
               "Ordre indicatif : scrutation \u2192 anti-ghosting \u2192 actionnement ; latence et fiabilite de " +
               "l'entree, pas d'images par seconde.";
    }
}
