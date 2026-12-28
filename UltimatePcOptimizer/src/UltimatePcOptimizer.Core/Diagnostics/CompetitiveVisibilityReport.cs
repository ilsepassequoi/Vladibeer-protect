namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation de la lisibilité en jeu compétitif.</summary>
public enum CompetitiveVisibilityReadiness
{
    /// <summary>Aucun réglage de lisibilité en attente : vue déjà dégagée pour la compétition.</summary>
    ClearForCompetitive,
    /// <summary>Au moins un réglage pourrait améliorer la lisibilité.</summary>
    TweaksCouldImproveVisibility
}

/// <summary>Bilan composé de la lisibilité compétitive (effets parasites + bloom/flare + ombres + vibrance).</summary>
public sealed record CompetitiveVisibilityAssessment(
    CompetitiveVisibilityReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les réglages de LISIBILITÉ orientés jeu compétitif — effets de
/// post-traitement qui brouillent la vue (<see cref="VisualClarityEffectsAdvisor"/>), bloom / lens flare
/// (<see cref="BloomLensFlareAdvisor"/>), rehaussement des ombres (<see cref="ShadowBoostAdvisor"/>) et
/// vibrance numérique (<see cref="DigitalVibranceAdvisor"/>) — en UN niveau de préparation + UNE étape
/// prioritaire, pour répondre à « que régler pour mieux repérer les ennemis ? » (spec fiches 23 / 53–62 —
/// affichage et réglages graphiques + règle de vérité fiche 00).
///
/// <para>Clé de lecture HONNÊTE : le rapport ne s'appuie PAS sur le simple drapeau « changement suggéré » de
/// chaque conseiller (celui des ombres et de la vibrance peut au contraire viser la FIDÉLITÉ hors
/// compétition), mais sur les verdicts réellement FAVORABLES À LA VISIBILITÉ : couper les effets parasites
/// en compétition, couper bloom/flare pour la clarté, essayer le rehaussement des ombres, monter un peu la
/// vibrance. Ordre INDICATIF par gain de lisibilité typique : effets parasites → bloom/flare → ombres →
/// vibrance. L'étape mise en avant reprend MOT POUR MOT le conseil dominant déjà vérifié ; le résumé
/// n'énumère que des verdicts et rappelle l'ordre.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> ce sont des PRÉFÉRENCES et des aides PERCEPTIVES — aucune ne promet de
/// FPS ni un avantage de visée garanti, et plusieurs sont de vrais arbitrages (contraste délavé, teintes
/// distordues, fatigue des yeux). Ce n'est pas un conseiller (hors garde-fou de catalogue) mais il porte son
/// propre test anti-promesse de FPS (sur l'étape ET le résumé). L'application ne modifie rien et guide.</para>
/// </summary>
public static class CompetitiveVisibilityReport
{
    public static CompetitiveVisibilityAssessment Evaluate(
        VisualClarityAdvice clutter,
        BloomLensFlareAdvice bloomLensFlare,
        ShadowBoostAdvice shadowBoost,
        DigitalVibranceAdvice vibrance)
    {
        ArgumentNullException.ThrowIfNull(clutter);
        ArgumentNullException.ThrowIfNull(bloomLensFlare);
        ArgumentNullException.ThrowIfNull(shadowBoost);
        ArgumentNullException.ThrowIfNull(vibrance);

        // Actions FAVORABLES À LA VISIBILITÉ (verdicts spécifiques, pas le drapeau générique ChangeSuggested).
        bool clutterAction = clutter.Verdict == VisualClarityVerdict.EnabledCompetitiveConsiderOff;
        bool bloomAction = bloomLensFlare.Verdict == BloomLensFlareVerdict.DisableForClarity;
        bool shadowAction = shadowBoost.Verdict == ShadowBoostVerdict.InactiveCompetitiveOptional;
        bool vibranceAction = vibrance.Verdict == DigitalVibranceVerdict.RaiseModeratelyForVisibility;

        bool anyAction = clutterAction || bloomAction || shadowAction || vibranceAction;
        CompetitiveVisibilityReadiness readiness = anyAction
            ? CompetitiveVisibilityReadiness.TweaksCouldImproveVisibility
            : CompetitiveVisibilityReadiness.ClearForCompetitive;

        // Étape dominante, par gain de lisibilité typique ; reprise MOT POUR MOT.
        string step =
            clutterAction ? clutter.Advice
            : bloomAction ? bloomLensFlare.Advice
            : shadowAction ? shadowBoost.Advice
            : vibranceAction ? vibrance.Advice
            : clutter.Advice; // rien à ajuster : l'état des effets parasites résume la lisibilité

        return new CompetitiveVisibilityAssessment(readiness, step,
            BuildSummary(clutter, bloomLensFlare, shadowBoost, vibrance));
    }

    private static string BuildSummary(
        VisualClarityAdvice cl, BloomLensFlareAdvice bl, ShadowBoostAdvice sb, DigitalVibranceAdvice vi)
    {
        string clLabel = cl.Verdict switch
        {
            VisualClarityVerdict.EnabledCompetitiveConsiderOff => "effets a couper",
            VisualClarityVerdict.NoneEnabledClear => "image nette",
            _ => "effets (gout)"
        };

        string blLabel = bl.Verdict switch
        {
            BloomLensFlareVerdict.DisableForClarity => "bloom/flare a couper",
            BloomLensFlareVerdict.NoneEnabledClearView => "bloom/flare off",
            _ => "bloom/flare (gout)"
        };

        string sbLabel = sb.Verdict switch
        {
            ShadowBoostVerdict.InactiveCompetitiveOptional => "boost ombres a essayer",
            ShadowBoostVerdict.ActiveCompetitiveReasonable => "boost ombres actif",
            ShadowBoostVerdict.ActiveNonCompetitiveConsiderNeutral => "boost ombres hors comp.",
            _ => "ombres neutres"
        };

        string viLabel = vi.Verdict switch
        {
            DigitalVibranceVerdict.RaiseModeratelyForVisibility => "vibrance a monter",
            DigitalVibranceVerdict.RaisedGoodCompetitiveBalance => "vibrance ok",
            DigitalVibranceVerdict.MaxedOptionalEaseForComfort => "vibrance max",
            DigitalVibranceVerdict.DefaultAccurateKeep => "vibrance defaut",
            _ => "vibrance (fidelite)"
        };

        string priority =
            cl.Verdict == VisualClarityVerdict.EnabledCompetitiveConsiderOff
                ? "Priorite : couper les effets qui brouillent (flou/DoF/grain)."
            : bl.Verdict == BloomLensFlareVerdict.DisableForClarity
                ? "Priorite : couper bloom / lens flare (eblouissement)."
            : sb.Verdict == ShadowBoostVerdict.InactiveCompetitiveOptional
                ? "Priorite : essayer le rehaussement des ombres (coins sombres)."
            : vi.Verdict == DigitalVibranceVerdict.RaiseModeratelyForVisibility
                ? "Priorite : monter un peu la vibrance (faire ressortir les ennemis)."
            : "Rien a ajuster pour la lisibilite competitive.";

        return $"Lisibilite competitive : {clLabel} \u00b7 {blLabel} \u00b7 {sbLabel} \u00b7 {viLabel}. {priority} " +
               "Ordre indicatif par gain de lisibilite : effets parasites \u2192 bloom/flare \u2192 ombres \u2192 " +
               "vibrance. Preferences perceptives, jamais de FPS ni d'avantage de visee garanti.";
    }
}
