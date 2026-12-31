namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de qualité des cheveux / de la pilosité en jeu.</summary>
public enum HairQualityLevel
{
    /// <summary>Basse (cheveux classiques, cartes de texture).</summary>
    Low,
    /// <summary>Moyenne.</summary>
    Medium,
    /// <summary>Haute (cheveux à mèches : HairWorks / TressFX).</summary>
    HighStrandBased,
    /// <summary>Niveau inconnu / non lu.</summary>
    Unknown
}

/// <summary>Verdict sur la qualité des cheveux.</summary>
public enum HairQualityVerdict
{
    /// <summary>GPU goulot + mèches : option coûteuse pour un gain cosmétique, redescendre.</summary>
    LowerStrandBasedForBoundGpu,
    /// <summary>GPU goulot + Moyenne : baisse possible mais modeste.</summary>
    LowerableModest,
    /// <summary>Basse : cosmétique, remonter seulement si marge GPU.</summary>
    LowCosmeticRaiseIfHeadroom,
    /// <summary>Niveau raisonnable dans le contexte : à garder.</summary>
    ReasonableKeep,
    /// <summary>Niveau inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de la qualité des cheveux + conseil guidé.</summary>
public sealed record HairQualityAdvice(
    HairQualityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la QUALITÉ DES CHEVEUX / DE LA PILOSITÉ en jeu — en particulier les cheveux « à
/// mèches » simulés (NVIDIA HairWorks, AMD TressFX) par opposition aux cheveux classiques en cartes de
/// texture — d'après le niveau (Basse / Moyenne / Haute à mèches / Inconnu) et le fait d'être GPU-goulot
/// (spec fiches 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : les cheveux à mèches simulés sont, historiquement, l'un des effets au COÛT GPU le
/// plus DISPROPORTIONNÉ pour un gain visuel modeste (tessellation et simulation par mèche). Le coût se
/// concentre sur les scènes à PERSONNAGES (soi-même, PNJ) et reste purement COSMÉTIQUE, sans intérêt
/// compétitif. Sous goulot GPU, revenir aux cheveux classiques est un levier facile ; hors goulot, c'est
/// affaire de goût.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le gain dépend du goulot GPU et se concentre
/// sur les scènes à personnages. Réglage guidé (options du jeu) et réversible ; l'application oriente
/// seulement. Relève, comme <see cref="ParticleQualityAdvisor"/>, d'un levier GPU dépendant de la scène, et
/// se distingue de <see cref="ShadowQualityAdvisor"/> (ombres, levier plus global).</para>
/// </summary>
public static class HairQualityAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Gain dépendant du " +
        "goulot GPU et concentré sur les scènes à personnages, effet cosmétique sans intérêt compétitif : " +
        "aucune promesse de FPS.";

    public static HairQualityAdvice Advise(HairQualityLevel level, bool gpuBound)
    {
        if (level == HairQualityLevel.Unknown)
        {
            return new HairQualityAdvice(HairQualityVerdict.UnknownCannotJudge, false,
                "Qualité des cheveux inconnue (non lue) : impossible de conseiller sans la valeur réelle." +
                Guidance);
        }

        if (gpuBound && level == HairQualityLevel.HighStrandBased)
        {
            return new HairQualityAdvice(HairQualityVerdict.LowerStrandBasedForBoundGpu, true,
                "GPU en goulot avec des cheveux à mèches simulés (HairWorks / TressFX) : c'est l'un des effets " +
                "au coût GPU le plus disproportionné pour un gain visuel modeste. Revenir aux cheveux " +
                "classiques est un levier facile, surtout dans les scènes à personnages." + Guidance);
        }

        if (gpuBound && level == HairQualityLevel.Medium)
        {
            return new HairQualityAdvice(HairQualityVerdict.LowerableModest, false,
                "GPU en goulot, cheveux déjà en « Moyenne » : baisser encore apporte un gain plus modeste. À " +
                "envisager seulement si les scènes à nombreux personnages chutent encore." + Guidance);
        }

        if (level == HairQualityLevel.Low)
        {
            return new HairQualityAdvice(HairQualityVerdict.LowCosmeticRaiseIfHeadroom, false,
                "Cheveux en « Basse » (cartes de texture classiques) : c'est cosmétique. Vous pouvez remonter " +
                "si vous avez de la marge GPU et aimez l'effet — ce n'est pas un réglage de performance." +
                Guidance);
        }

        return new HairQualityAdvice(HairQualityVerdict.ReasonableKeep, false,
            "Qualité des cheveux raisonnable dans ce contexte (pas de goulot GPU) : à garder selon votre goût." +
            Guidance);
    }
}
