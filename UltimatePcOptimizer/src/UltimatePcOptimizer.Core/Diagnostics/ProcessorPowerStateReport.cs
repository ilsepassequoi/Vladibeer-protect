namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation de la gestion des fréquences du processeur.</summary>
public enum ProcessorPowerStateReadiness
{
    /// <summary>Plancher et plafond laissent le processeur gérer ses fréquences : rien à ajuster.</summary>
    Correct,
    /// <summary>Un réglage (plancher ou plafond) gagnerait à être ajusté.</summary>
    ActionWouldImprove
}

/// <summary>Bilan composé des états minimal et maximal du processeur.</summary>
public sealed record ProcessorPowerStateAssessment(
    ProcessorPowerStateReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les deux bornes de gestion de l'alimentation du processeur — l'état MINIMAL
/// (<see cref="MinimumProcessorStateAdvisor"/>, le plancher) et l'état MAXIMAL
/// (<see cref="MaximumProcessorStateAdvisor"/>, le plafond) — en UN niveau de préparation lisible + UNE étape
/// prioritaire, pour répondre à « mon processeur est-il libre de monter en fréquence ? » (spec fiche 36 —
/// plan d'alimentation + règle de vérité fiche 00).
///
/// <para>Ordre honnête de l'étape : le PLAFOND réduit sur secteur d'abord (il limite réellement les
/// performances et le turbo), puis le PLANCHER épinglé en haut (tweak « gaming » trompeur qui chauffe et rogne
/// la marge de turbo). L'étape mise en avant reprend MOT POUR MOT le conseil dominant déjà vérifié ; le résumé
/// n'énumère que des verdicts et la priorité.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de laisser le processeur gérer ses
/// fréquences (température, consommation, turbo), pas d'un levier de cadence. Quand une valeur reste
/// « inconnue » (illisible), le résumé le signale au lieu de prétendre que tout est en ordre. Ce n'est pas un
/// conseiller (hors garde-fou de catalogue) mais il porte son propre test anti-promesse de FPS. L'application
/// ne modifie rien.</para>
/// </summary>
public static class ProcessorPowerStateReport
{
    public static ProcessorPowerStateAssessment Evaluate(
        MinimumProcessorStateAdvice minimum, MaximumProcessorStateAdvice maximum)
    {
        ArgumentNullException.ThrowIfNull(minimum);
        ArgumentNullException.ThrowIfNull(maximum);

        bool anyAction = minimum.ChangeSuggested || maximum.ChangeSuggested;

        ProcessorPowerStateReadiness readiness =
            anyAction ? ProcessorPowerStateReadiness.ActionWouldImprove : ProcessorPowerStateReadiness.Correct;

        string primaryStep =
            maximum.ChangeSuggested ? maximum.Advice
            : minimum.ChangeSuggested ? minimum.Advice
            : maximum.Advice; // Correct : ancre informative sur le plafond

        return new ProcessorPowerStateAssessment(readiness, primaryStep,
            BuildSummary(minimum, maximum));
    }

    private static string BuildSummary(MinimumProcessorStateAdvice minimum, MaximumProcessorStateAdvice maximum)
    {
        string minLabel = minimum.Verdict switch
        {
            MinimumProcessorStateVerdict.DefaultLowOptimal => "plancher bas (ok)",
            MinimumProcessorStateVerdict.ElevatedConsiderLowering => "plancher eleve",
            MinimumProcessorStateVerdict.Pinned100Reconsider => "plancher a 100%",
            _ => "plancher inconnu"
        };

        string maxLabel = maximum.Verdict switch
        {
            MaximumProcessorStateVerdict.Full100Optimal => "plafond 100% (ok)",
            MaximumProcessorStateVerdict.ReducedOnBatteryTradeoff => "plafond reduit (batterie)",
            MaximumProcessorStateVerdict.ReducedOnAcRaiseForPerformance => "plafond reduit (secteur)",
            _ => "plafond inconnu"
        };

        bool unknown = minimum.Verdict == MinimumProcessorStateVerdict.Unknown
                       || maximum.Verdict == MaximumProcessorStateVerdict.Unknown;

        string priority =
            maximum.ChangeSuggested && minimum.ChangeSuggested ? "Priorite : plafond \u2192 plancher."
            : maximum.ChangeSuggested ? "Priorite : remonter le plafond."
            : minimum.ChangeSuggested ? "Priorite : abaisser le plancher."
            : unknown ? "Valeur(s) illisible(s) : verifier le reglage."
            : "Gestion des frequences correcte.";

        return $"Etat du processeur : {minLabel} \u00b7 {maxLabel}. {priority}";
    }
}
