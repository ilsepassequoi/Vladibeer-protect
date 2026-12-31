namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de fiabilité du suivi de la souris.</summary>
public enum MouseTrackingReadiness
{
    /// <summary>Surface et distance de décollement n'appellent aucune action : suivi fiable.</summary>
    Reliable,
    /// <summary>Un réglage (surface ou LOD) gagnerait à être ajusté.</summary>
    ActionWouldImprove
}

/// <summary>Bilan composé du suivi de la souris (surface + distance de décollement).</summary>
public sealed record MouseTrackingAssessment(
    MouseTrackingReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les deux axes du SUIVI de la souris pilotés par le symptôme — la SURFACE
/// (<see cref="MouseSurfaceAdvisor"/>) et la DISTANCE DE DÉCOLLEMENT (<see cref="MouseLiftOffDistanceAdvisor"/>) —
/// en UN niveau de fiabilité lisible + UNE étape prioritaire, pour répondre à « mon suivi est-il fiable ? »
/// (spec fiche 67 — périphériques + règle de vérité fiche 00).
///
/// <para>Ordre honnête de l'étape : la SURFACE d'abord (elle est fondamentale — sur une surface inadaptée, une
/// calibration de LOD ne tiendra pas), puis la distance de décollement. L'étape mise en avant reprend MOT POUR
/// MOT le conseil dominant déjà vérifié ; le résumé n'énumère que des verdicts et la priorité.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de constance du suivi / précision de
/// visée, pas de cadence. Ce n'est pas un conseiller (hors garde-fou de catalogue) mais il porte son propre
/// test anti-promesse de FPS. L'application ne modifie rien.</para>
/// </summary>
public static class MouseTrackingReport
{
    public static MouseTrackingAssessment Evaluate(
        MouseSurfaceAdvice surface, MouseLiftOffDistanceAdvice liftOff)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(liftOff);

        bool anyAction = surface.ChangeSuggested || liftOff.ChangeSuggested;

        MouseTrackingReadiness readiness =
            anyAction ? MouseTrackingReadiness.ActionWouldImprove : MouseTrackingReadiness.Reliable;

        string primaryStep =
            surface.ChangeSuggested ? surface.Advice
            : liftOff.ChangeSuggested ? liftOff.Advice
            : surface.Advice; // fiable : ancre informative sur la surface

        return new MouseTrackingAssessment(readiness, primaryStep, BuildSummary(surface, liftOff));
    }

    private static string BuildSummary(MouseSurfaceAdvice surface, MouseLiftOffDistanceAdvice liftOff)
    {
        string surfaceLabel = surface.Verdict switch
        {
            MouseSurfaceVerdict.SuitableNoSymptomFine => "surface ok",
            MouseSurfaceVerdict.SuitableButSymptomInvestigate => "surface ok mais symptome",
            MouseSurfaceVerdict.UnsuitableNoSymptomOptional => "surface inadaptee (sans symptome)",
            _ => "surface inadaptee + symptome"
        };

        string lodLabel = liftOff.Verdict switch
        {
            MouseLiftOffDistanceVerdict.NoSymptomFine => "LOD ok",
            MouseLiftOffDistanceVerdict.JumpsLowerLod => "LOD trop haute",
            MouseLiftOffDistanceVerdict.CutsOutRaiseOrCalibrate => "LOD trop basse",
            _ => "LOD a recalibrer"
        };

        string priority =
            surface.ChangeSuggested && liftOff.ChangeSuggested ? "Priorite : surface \u2192 LOD."
            : surface.ChangeSuggested ? "Priorite : la surface."
            : liftOff.ChangeSuggested ? "Priorite : la LOD."
            : "Suivi fiable.";

        return $"Suivi souris : {surfaceLabel} \u00b7 {lodLabel}. {priority}";
    }
}
