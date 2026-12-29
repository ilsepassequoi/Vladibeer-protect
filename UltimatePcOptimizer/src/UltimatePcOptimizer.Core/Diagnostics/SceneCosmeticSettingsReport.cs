namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation des leviers cosmétiques dépendant de la scène.</summary>
public enum SceneCosmeticReadiness
{
    /// <summary>Aucun levier signalé : effets, eau, végétation et cheveux cohérents avec le contexte.</summary>
    NoLeverFlagged,
    /// <summary>Au moins un levier cosmétique est signalé pour ajustement.</summary>
    LeversFlagged
}

/// <summary>Bilan composé des leviers cosmétiques dépendant de la scène.</summary>
public sealed record SceneCosmeticSettingsAssessment(
    SceneCosmeticReadiness Readiness,
    int FlaggedLeverCount,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les QUATRE leviers graphiques cosmétiques DÉPENDANT DE LA SCÈNE — les
/// EFFETS / PARTICULES (<see cref="ParticleQualityAdvisor"/>), la QUALITÉ DE L'EAU
/// (<see cref="WaterQualityAdvisor"/>), la VÉGÉTATION (<see cref="FoliageQualityAdvisor"/>) et les CHEVEUX
/// (<see cref="HairQualityAdvisor"/>) — en UN niveau de préparation lisible + UNE étape prioritaire, pour
/// répondre à « le GPU plafonne encore : quels leviers SECONDAIRES ajuster ? » (spec fiches 53–62 — réglages
/// graphiques + règle de vérité fiche 00).
///
/// <para>Ces quatre leviers forment le SECOND rang, à considérer APRÈS les gros leviers structurels composés
/// par <see cref="GraphicsSettingsReport"/> (lancer de rayons, ombres, anticrénelage, occlusion ambiante). Ils
/// sont purement cosmétiques et leur coût DÉPEND DE LA SCÈNE (particules dans l'action, eau près de l'eau,
/// végétation en monde ouvert, cheveux en scènes à personnages) : l'ordre affiché est donc INDICATIF. L'étape
/// mise en avant reprend MOT POUR MOT le conseil dominant déjà vérifié (le premier levier, dans l'ordre
/// effets → eau → végétation → cheveux, qui suggère un changement) ; le résumé n'énumère que des verdicts.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — baisser ces réglages rend un peu de budget GPU
/// dans les scènes concernées au prix de l'image, c'est un arbitrage et non un gain. Ce n'est pas un conseiller
/// (hors garde-fou de catalogue) mais il porte son propre test anti-promesse de FPS (sur l'étape ET le résumé).
/// L'application ne modifie rien et guide (options du jeu laissées à l'utilisateur).</para>
/// </summary>
public static class SceneCosmeticSettingsReport
{
    public static SceneCosmeticSettingsAssessment Evaluate(
        ParticleQualityAdvice particles,
        WaterQualityAdvice water,
        FoliageQualityAdvice foliage,
        HairQualityAdvice hair)
    {
        ArgumentNullException.ThrowIfNull(particles);
        ArgumentNullException.ThrowIfNull(water);
        ArgumentNullException.ThrowIfNull(foliage);
        ArgumentNullException.ThrowIfNull(hair);

        int flagged =
            (particles.ChangeSuggested ? 1 : 0) +
            (water.ChangeSuggested ? 1 : 0) +
            (foliage.ChangeSuggested ? 1 : 0) +
            (hair.ChangeSuggested ? 1 : 0);

        SceneCosmeticReadiness readiness =
            flagged > 0 ? SceneCosmeticReadiness.LeversFlagged : SceneCosmeticReadiness.NoLeverFlagged;

        // Étape dominante, dans l'ordre indicatif ; reprise MOT POUR MOT du conseil déjà vérifié.
        string step =
            particles.ChangeSuggested ? particles.Advice
            : water.ChangeSuggested ? water.Advice
            : foliage.ChangeSuggested ? foliage.Advice
            : hair.ChangeSuggested ? hair.Advice
            : "Aucun levier cosmétique dépendant de la scène n'est signalé : effets/particules, eau, végétation " +
              "et cheveux sont cohérents avec votre contexte (pas de goulot sur ces postes). À ne considérer que " +
              "si le GPU plafonne encore APRÈS les gros leviers (lancer de rayons, ombres, anticrénelage, " +
              "occlusion ambiante). Réglages guidés (options du jeu), réversibles ; l'application ne modifie rien.";

        return new SceneCosmeticSettingsAssessment(readiness, flagged, step,
            BuildSummary(particles, water, foliage, hair));
    }

    private static string BuildSummary(
        ParticleQualityAdvice particles,
        WaterQualityAdvice water,
        FoliageQualityAdvice foliage,
        HairQualityAdvice hair)
    {
        string paLabel = particles.Verdict == ParticleQualityVerdict.UnknownCannotJudge ? "effets n/a"
            : particles.ChangeSuggested ? "effets a baisser" : "effets ok";

        string waLabel = water.Verdict == WaterQualityVerdict.UnknownCannotJudge ? "eau n/a"
            : water.ChangeSuggested ? "eau a baisser" : "eau ok";

        string foLabel = foliage.Verdict == FoliageQualityVerdict.UnknownCannotJudge ? "vegetation n/a"
            : foliage.ChangeSuggested ? "vegetation a baisser" : "vegetation ok";

        string haLabel = hair.Verdict == HairQualityVerdict.UnknownCannotJudge ? "cheveux n/a"
            : hair.ChangeSuggested ? "cheveux a baisser" : "cheveux ok";

        string priority =
            particles.ChangeSuggested ? "Priorite : ajuster les effets/particules."
            : water.ChangeSuggested ? "Priorite : baisser la qualite de l'eau."
            : foliage.ChangeSuggested ? "Priorite : baisser la vegetation."
            : hair.ChangeSuggested ? "Priorite : repasser les cheveux en standard."
            : "Leviers cosmetiques dependant de la scene coherents.";

        return $"Leviers cosmetiques (scene) : {paLabel} \u00b7 {waLabel} \u00b7 {foLabel} \u00b7 {haLabel}. " +
               $"{priority} Ordre indicatif (dependant de la scene) : effets \u2192 eau \u2192 vegetation " +
               "\u2192 cheveux ; a considerer APRES les gros leviers (lancer de rayons, ombres, anticrenelage, " +
               "occlusion ambiante).";
    }
}
