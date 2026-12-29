namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation des leviers de charge CPU dépendant de la scène.</summary>
public enum CpuSceneLoadReadiness
{
    /// <summary>Aucun levier signalé : distance d'affichage, foule et physique de base cohérentes.</summary>
    NoLeverFlagged,
    /// <summary>Au moins un levier à dominante CPU est signalé pour baisse sous goulot CPU.</summary>
    LeversFlagged
}

/// <summary>Bilan composé des leviers de charge CPU dépendant de la scène.</summary>
public sealed record CpuSceneLoadAssessment(
    CpuSceneLoadReadiness Readiness,
    int FlaggedLeverCount,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les leviers graphiques À DOMINANTE CPU dépendant de la scène — la DISTANCE
/// D'AFFICHAGE (<see cref="DrawDistanceAdvisor"/>), la DENSITÉ DE FOULE / PNJ
/// (<see cref="CrowdDensityAdvisor"/>) et la PHYSIQUE DE BASE (<see cref="PhysicsQualityAdvisor"/>) — en UN
/// niveau de préparation lisible + UNE étape prioritaire, pour répondre à « le CPU est mon goulot dans les
/// scènes chargées : que baisser ? » (spec fiches 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Pendant côté CPU des rapports GPU <see cref="GraphicsSettingsReport"/> (gros leviers structurels) et
/// <see cref="SceneCosmeticSettingsReport"/> (leviers cosmétiques de scène). Ces trois leviers pèsent surtout
/// sur le CPU (appels de rendu pour la distance, IA/animation par PNJ pour la foule, simulation pour la
/// physique de base) et se concentrent sur les mondes ouverts / villes animées / scènes de destruction.</para>
///
/// <para>Comme <see cref="CompetitiveVisibilityReport"/>, ce rapport ne s'appuie PAS aveuglément sur le drapeau
/// générique « changement suggéré » : pour la physique, seul le verdict réellement CPU
/// (<see cref="PhysicsQualityVerdict.LowerForCpuBoundInPhysicsScenes"/>) est compté — le verdict des effets
/// physiques AVANCÉS (GPU PhysX) est, lui, un levier GPU et n'entre pas dans un bilan CPU. L'ordre affiché est
/// INDICATIF (coût dépendant de la scène) ; l'étape mise en avant reprend MOT POUR MOT le conseil dominant
/// déjà vérifié ; le résumé n'énumère que des verdicts.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — baisser ces réglages allège le CPU dans les
/// scènes concernées au prix du détail/de l'immersion (arbitrage, pas un gain). Rejette les entrées nulles. Ce
/// n'est pas un conseiller (hors garde-fou de catalogue) mais il porte son propre test anti-promesse de FPS
/// (sur l'étape ET le résumé). L'application ne modifie rien et guide.</para>
/// </summary>
public static class CpuSceneLoadReport
{
    public static CpuSceneLoadAssessment Evaluate(
        DrawDistanceAdvice drawDistance,
        CrowdDensityAdvice crowd,
        PhysicsQualityAdvice physics)
    {
        ArgumentNullException.ThrowIfNull(drawDistance);
        ArgumentNullException.ThrowIfNull(crowd);
        ArgumentNullException.ThrowIfNull(physics);

        // La physique n'est comptée QUE sur son verdict CPU : le GPU PhysX est un levier GPU, pas CPU.
        bool physicsCpuFlagged = physics.Verdict == PhysicsQualityVerdict.LowerForCpuBoundInPhysicsScenes;

        int flagged =
            (drawDistance.ChangeSuggested ? 1 : 0) +
            (crowd.ChangeSuggested ? 1 : 0) +
            (physicsCpuFlagged ? 1 : 0);

        CpuSceneLoadReadiness readiness =
            flagged > 0 ? CpuSceneLoadReadiness.LeversFlagged : CpuSceneLoadReadiness.NoLeverFlagged;

        string step =
            drawDistance.ChangeSuggested ? drawDistance.Advice
            : crowd.ChangeSuggested ? crowd.Advice
            : physicsCpuFlagged ? physics.Advice
            : "Aucun levier de charge CPU de scène n'est signalé : distance d'affichage, densité de foule et " +
              "physique de base sont cohérentes avec votre contexte (pas de goulot CPU sur ces postes). Si le " +
              "GPU est votre goulot, voyez plutôt les leviers GPU (`GraphicsSettingsReport`, " +
              "`SceneCosmeticSettingsReport`). Réglages guidés (options du jeu), réversibles ; l'application ne " +
              "modifie rien.";

        return new CpuSceneLoadAssessment(readiness, flagged, step,
            BuildSummary(drawDistance, crowd, physics, physicsCpuFlagged));
    }

    private static string BuildSummary(
        DrawDistanceAdvice drawDistance,
        CrowdDensityAdvice crowd,
        PhysicsQualityAdvice physics,
        bool physicsCpuFlagged)
    {
        string ddLabel = drawDistance.ChangeSuggested ? "distance a baisser" : "distance ok";

        string crLabel = crowd.Verdict == CrowdDensityVerdict.UnknownCannotJudge ? "foule n/a"
            : crowd.ChangeSuggested ? "foule a baisser" : "foule ok";

        string phLabel = physics.Verdict == PhysicsQualityVerdict.UnknownCannotJudge ? "physique n/a"
            : physicsCpuFlagged ? "physique (CPU) a baisser" : "physique ok";

        string priority =
            drawDistance.ChangeSuggested ? "Priorite : baisser la distance d'affichage (levier CPU le plus efficace)."
            : crowd.ChangeSuggested ? "Priorite : baisser la densite de foule."
            : physicsCpuFlagged ? "Priorite : baisser la physique de base (CPU)."
            : "Charge CPU de scene coherente.";

        return $"Charge CPU de scene : {ddLabel} \u00b7 {crLabel} \u00b7 {phLabel}. {priority} " +
               "Ordre indicatif : distance d'affichage \u2192 densite de foule \u2192 physique de base ; " +
               "leviers a dominante CPU, distincts des leviers GPU (voir GraphicsSettingsReport / " +
               "SceneCosmeticSettingsReport).";
    }
}
