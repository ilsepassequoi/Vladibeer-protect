using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de qualité des particules / effets en jeu.</summary>
public enum ParticleQualityLevel
{
    /// <summary>Basse.</summary>
    Low,
    /// <summary>Moyenne.</summary>
    Medium,
    /// <summary>Haute.</summary>
    High,
    /// <summary>Niveau inconnu / non lu.</summary>
    Unknown
}

/// <summary>Verdict sur la qualité des particules / effets.</summary>
public enum ParticleQualityVerdict
{
    /// <summary>Compétition + Haute : les effets denses encombrent la vue, envisager de baisser.</summary>
    HighCluttersVisibilityConsiderLower,
    /// <summary>GPU goulot + Haute : levier GPU ciblé sur les scènes chargées en effets.</summary>
    LowerForBoundGpu,
    /// <summary>GPU goulot + Moyenne : baisse possible mais modeste, selon les scènes d'effets.</summary>
    LowerableModestIfEffectScenesDip,
    /// <summary>Basse : cosmétique, remonter seulement si marge GPU.</summary>
    LowCosmeticRaiseIfHeadroom,
    /// <summary>Niveau raisonnable dans le contexte : à garder.</summary>
    ReasonableKeep,
    /// <summary>Niveau inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de la qualité des particules / effets + conseil guidé.</summary>
public sealed record ParticleQualityAdvice(
    ParticleQualityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la QUALITÉ DES PARTICULES / EFFETS en jeu (fumée, explosions, étincelles, débris) —
/// d'après le niveau (Basse / Moyenne / Haute / Inconnu), le fait d'être GPU-goulot et le scénario d'usage
/// (spec fiches 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : la qualité des effets est un LEVIER DE TEMPS GPU concentré sur les MOMENTS
/// CHARGÉS (combats, explosions) — c'est là que les images chutent, donc le baisser cible précisément ces
/// à-coups plutôt que d'apporter un gain plat. C'est aussi un facteur de LISIBILITÉ : des effets denses
/// (fumée, flashs) peuvent encombrer la vue et masquer un adversaire en compétition. Hors goulot GPU, c'est
/// surtout cosmétique : inutile de baisser, inutile de pousser au-delà de ce que la carte encaisse.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le gain dépend du goulot GPU et se concentre
/// sur les scènes d'effets, et l'angle compétitif relève de la lisibilité, pas de la cadence. Réglage guidé
/// (options du jeu) et réversible ; l'application oriente seulement. Distinct de
/// <see cref="ShadowQualityAdvisor"/> (ombres, autre levier GPU) et de
/// <see cref="VisualClarityEffectsAdvisor"/> (effets de post-traitement qui brouillent la vue).</para>
/// </summary>
public static class ParticleQualityAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Gain dépendant du " +
        "goulot GPU et concentré sur les scènes d'effets, angle compétitif de lisibilité : aucune promesse de " +
        "FPS.";

    public static ParticleQualityAdvice Advise(
        ParticleQualityLevel level,
        bool gpuBound,
        UsageScenario scenario)
    {
        if (level == ParticleQualityLevel.Unknown)
        {
            return new ParticleQualityAdvice(ParticleQualityVerdict.UnknownCannotJudge, false,
                "Qualité des particules inconnue (non lue) : impossible de conseiller sans la valeur réelle." +
                Guidance);
        }

        if (scenario == UsageScenario.Competitive && level == ParticleQualityLevel.High)
        {
            return new ParticleQualityAdvice(ParticleQualityVerdict.HighCluttersVisibilityConsiderLower, true,
                "Effets au maximum en compétition : fumée, flashs et débris denses peuvent encombrer la vue et " +
                "masquer un adversaire. Baisser la qualité des effets rend la lecture plus propre (et soulage " +
                "le GPU dans les scènes chargées)." + Guidance);
        }

        if (gpuBound && level == ParticleQualityLevel.High)
        {
            return new ParticleQualityAdvice(ParticleQualityVerdict.LowerForBoundGpu, true,
                "GPU en goulot avec des effets au maximum : c'est dans les scènes chargées (combats, " +
                "explosions) que les images chutent. Baisser la qualité des effets est un levier GPU ciblé sur " +
                "ces à-coups." + Guidance);
        }

        if (gpuBound && level == ParticleQualityLevel.Medium)
        {
            return new ParticleQualityAdvice(ParticleQualityVerdict.LowerableModestIfEffectScenesDip, false,
                "GPU en goulot, effets déjà en « Moyenne » : baisser encore apporte un gain plus modeste. À " +
                "envisager seulement si les scènes très chargées en effets chutent encore." + Guidance);
        }

        if (level == ParticleQualityLevel.Low)
        {
            return new ParticleQualityAdvice(ParticleQualityVerdict.LowCosmeticRaiseIfHeadroom, false,
                "Effets en « Basse » : c'est cosmétique. Vous pouvez remonter vers « Moyenne » si vous avez de " +
                "la marge GPU et souhaitez de plus beaux effets — ce n'est pas un réglage de performance." +
                Guidance);
        }

        return new ParticleQualityAdvice(ParticleQualityVerdict.ReasonableKeep, false,
            "Qualité des effets raisonnable dans ce contexte (pas de goulot GPU, hors compétition exigeante) : " +
            "à garder selon votre goût." + Guidance);
    }
}
