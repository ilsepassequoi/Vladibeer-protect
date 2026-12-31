using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la génération d'images (DLSS 3 FG / FSR 3 FG / AFMF).</summary>
public enum FrameGenerationVerdict
{
    /// <summary>Le jeu ne propose pas de génération d'images : rien à activer ici.</summary>
    NotSupportedByGame,
    /// <summary>Profil compétition : à éviter (elle ajoute de la latence d'entrée).</summary>
    CompetitiveAvoidLatency,
    /// <summary>Cadence de base trop basse : déconseillée (latence et artefacts amplifiés).</summary>
    LowBaseFrameRateNotRecommended,
    /// <summary>Activée (hors compétition, base correcte) : plus de fluidité mais latence ajoutée.</summary>
    EnabledSmoothnessTradeoff,
    /// <summary>Prise en charge, désactivée (hors compétition, base correcte) : option de fluidité.</summary>
    SupportedOffOptionalForSmoothness
}

/// <summary>Bilan de la génération d'images + conseil guidé.</summary>
public sealed record FrameGenerationAdvice(
    FrameGenerationVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la GÉNÉRATION D'IMAGES (DLSS 3 Frame Generation, FSR 3 Frame Generation, AFMF) —
/// qui INTERCALE des images interpolées pour élever la cadence AFFICHÉE — d'après la prise en charge par le
/// jeu, une cadence de base suffisante, l'état d'activation et le scénario (spec fiche 23/67 — affichage +
/// règle de vérité fiche 00). Distinct de <see cref="UpscalingAdvisor"/> (reconstruction, qui N'ajoute PAS de
/// latence) : la génération d'images, elle, AJOUTE de la latence.
///
/// <para>Position honnête — ce n'est pas un gain « gratuit » :
/// <list type="bullet">
/// <item>Elle élève la cadence AFFICHÉE et lisse le mouvement, MAIS ajoute de la latence d'entrée (les images
/// intercalées ne répondent pas à vos actions) : on l'annonce, sans chiffre de FPS.</item>
/// <item>En COMPÉTITION, la latence prime : à éviter. On conseille plutôt reconstruction + réducteur de
/// latence.</item>
/// <item>Elle a besoin d'une cadence de BASE déjà correcte ; sur une base trop basse, latence et artefacts
/// sont amplifiés — relever d'abord la base (réglages, reconstruction).</item>
/// <item>Hors compétition et avec une base correcte, c'est une OPTION de fluidité (solo, écran à haute
/// fréquence), à associer à un réducteur de latence.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée ; la cadence « affichée » est
/// distinguée de la réactivité, et la contrepartie de latence est toujours dite. Le changement n'est suggéré
/// que pour DÉSACTIVER dans un contexte défavorable (compétition, ou base trop basse). Réglage guidé (options
/// du jeu) ; l'application ne modifie rien. Le scénario pilote le verdict compétition.</para>
/// </summary>
public static class FrameGenerationAdvisor
{
    private const string Guidance =
        " Réglage guidé (options graphiques du jeu) ; l'application ne modifie rien. Aucune promesse de FPS.";

    public static FrameGenerationAdvice Advise(
        bool gameSupportsFrameGeneration, bool adequateBaseFrameRate, bool frameGenEnabled, UsageScenario scenario)
    {
        if (!gameSupportsFrameGeneration)
        {
            return new FrameGenerationAdvice(FrameGenerationVerdict.NotSupportedByGame, false,
                "Ce jeu ne propose pas de génération d'images (DLSS 3 FG / FSR 3 FG / AFMF) : il n'y a rien à " +
                "activer ici." + Guidance);
        }

        if (scenario == UsageScenario.Competitive)
        {
            return new FrameGenerationAdvice(FrameGenerationVerdict.CompetitiveAvoidLatency, frameGenEnabled,
                "En compétition, la latence prime : la génération d'images élève la cadence affichée mais " +
                "ajoute de la latence d'entrée (les images intercalées ne répondent pas à vos actions). " +
                (frameGenEnabled ? "Désactivez-la" : "Laissez-la désactivée") +
                " ; préférez la reconstruction associée à un réducteur de latence." + Guidance);
        }

        if (!adequateBaseFrameRate)
        {
            return new FrameGenerationAdvice(FrameGenerationVerdict.LowBaseFrameRateNotRecommended, frameGenEnabled,
                "Votre cadence de BASE est trop basse pour la génération d'images : sur une base faible, elle " +
                "amplifie la latence et les artefacts. " +
                (frameGenEnabled ? "Désactivez-la et relevez" : "Relevez") +
                " d'abord la cadence de base (réglages graphiques, reconstruction) avant de l'envisager." +
                Guidance);
        }

        if (frameGenEnabled)
        {
            return new FrameGenerationAdvice(FrameGenerationVerdict.EnabledSmoothnessTradeoff, false,
                "La génération d'images est active (hors compétition, base correcte) : le mouvement est plus " +
                "fluide, au prix d'un peu de latence d'entrée. C'est un compromis raisonnable en solo ou sur " +
                "écran à haute fréquence ; associez-la à un réducteur de latence." + Guidance);
        }

        return new FrameGenerationAdvice(FrameGenerationVerdict.SupportedOffOptionalForSmoothness, false,
            "La génération d'images est prise en charge et désactivée (hors compétition, base correcte) : " +
            "c'est une OPTION de fluidité (solo, écran à haute fréquence), à activer si vous acceptez un peu de " +
            "latence d'entrée en échange d'un mouvement plus lisse. C'est une préférence." + Guidance);
    }
}
