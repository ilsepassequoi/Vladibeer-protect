namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de qualité de l'eau (réflexions, réfraction, simulation) en jeu.</summary>
public enum WaterQualityLevel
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

/// <summary>Verdict sur la qualité de l'eau.</summary>
public enum WaterQualityVerdict
{
    /// <summary>GPU goulot + Haute : levier GPU ciblé dans les scènes riches en eau.</summary>
    LowerForBoundInWaterScenes,
    /// <summary>GPU goulot + Moyenne : baisse possible mais modeste.</summary>
    LowerableModest,
    /// <summary>Basse : cosmétique, remonter seulement si marge GPU.</summary>
    LowCosmeticRaiseIfHeadroom,
    /// <summary>Niveau raisonnable dans le contexte : à garder.</summary>
    ReasonableKeep,
    /// <summary>Niveau inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de la qualité de l'eau + conseil guidé.</summary>
public sealed record WaterQualityAdvice(
    WaterQualityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la QUALITÉ DE L'EAU en jeu (réflexions, réfraction, caustiques, simulation /
/// tessellation des surfaces d'eau) — d'après le niveau (Basse / Moyenne / Haute / Inconnu) et le fait d'être
/// GPU-goulot (spec fiches 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : l'eau est un réglage à dominante GPU, coûteux surtout dans les scènes RICHES EN
/// EAU (océans, rivières, lacs) — c'est là que les images peuvent chuter, donc le baisser cible ces à-coups
/// plutôt que d'apporter un gain plat. C'est un réglage essentiellement COSMÉTIQUE, sans intérêt compétitif
/// (l'eau ne masque pas d'adversaire). Hors goulot GPU, inutile de le baisser ; inutile aussi de le pousser
/// au-delà de ce que la carte encaisse.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le gain dépend du goulot GPU et se concentre
/// sur les scènes d'eau. Réglage guidé (options du jeu) et réversible ; l'application oriente seulement.
/// Partage des mécanismes avec <see cref="ReflectionsAdvisor"/> (l'eau s'appuie sur des réflexions) et
/// relève, comme <see cref="ParticleQualityAdvisor"/>, d'un levier GPU dépendant de la scène.</para>
/// </summary>
public static class WaterQualityAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Gain dépendant du " +
        "goulot GPU et concentré sur les scènes d'eau, réglage cosmétique sans intérêt compétitif : aucune " +
        "promesse de FPS.";

    public static WaterQualityAdvice Advise(WaterQualityLevel level, bool gpuBound)
    {
        if (level == WaterQualityLevel.Unknown)
        {
            return new WaterQualityAdvice(WaterQualityVerdict.UnknownCannotJudge, false,
                "Qualité de l'eau inconnue (non lue) : impossible de conseiller sans la valeur réelle." +
                Guidance);
        }

        if (gpuBound && level == WaterQualityLevel.High)
        {
            return new WaterQualityAdvice(WaterQualityVerdict.LowerForBoundInWaterScenes, true,
                "GPU en goulot avec l'eau au maximum : réflexions, réfraction et simulation des surfaces d'eau " +
                "sont coûteuses dans les scènes riches en eau (océans, rivières). La baisser est un levier GPU " +
                "ciblé sur ces à-coups." + Guidance);
        }

        if (gpuBound && level == WaterQualityLevel.Medium)
        {
            return new WaterQualityAdvice(WaterQualityVerdict.LowerableModest, false,
                "GPU en goulot, qualité de l'eau déjà en « Moyenne » : baisser encore apporte un gain plus " +
                "modeste. À envisager seulement si les scènes très aquatiques chutent encore." + Guidance);
        }

        if (level == WaterQualityLevel.Low)
        {
            return new WaterQualityAdvice(WaterQualityVerdict.LowCosmeticRaiseIfHeadroom, false,
                "Qualité de l'eau en « Basse » : c'est cosmétique. Vous pouvez remonter vers « Moyenne » si " +
                "vous avez de la marge GPU et souhaitez de plus belles surfaces d'eau — ce n'est pas un réglage " +
                "de performance." + Guidance);
        }

        return new WaterQualityAdvice(WaterQualityVerdict.ReasonableKeep, false,
            "Qualité de l'eau raisonnable dans ce contexte (pas de goulot GPU) : à garder selon votre goût." +
            Guidance);
    }
}
