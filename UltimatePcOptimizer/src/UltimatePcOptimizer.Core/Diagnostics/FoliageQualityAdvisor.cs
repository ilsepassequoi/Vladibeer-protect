using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de qualité de la végétation / du feuillage (herbe, buissons, arbres) en jeu.</summary>
public enum FoliageQualityLevel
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

/// <summary>Verdict sur la qualité de la végétation / du feuillage.</summary>
public enum FoliageQualityVerdict
{
    /// <summary>Goulot + Haute : levier efficace dans les mondes ouverts denses en végétation.</summary>
    LowerForBoundInOpenWorlds,
    /// <summary>Goulot + Moyenne : baisse possible mais modeste.</summary>
    LowerableModest,
    /// <summary>Compétition + Haute (hors goulot) : avantage de visibilité INCERTAIN (souvent plafonné).</summary>
    HighVisibilityCaveatOptional,
    /// <summary>Basse : cosmétique, remonter seulement si marge.</summary>
    LowCosmeticRaiseIfHeadroom,
    /// <summary>Niveau raisonnable dans le contexte : à garder.</summary>
    ReasonableKeep,
    /// <summary>Niveau inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de la qualité de la végétation / du feuillage + conseil guidé.</summary>
public sealed record FoliageQualityAdvice(
    FoliageQualityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la QUALITÉ DE LA VÉGÉTATION / DU FEUILLAGE en jeu (herbe, buissons, arbres, densité
/// et distance d'affichage de la végétation) — d'après le niveau (Basse / Moyenne / Haute / Inconnu), le fait
/// d'être en goulot (CPU ou GPU) et le scénario d'usage (spec fiches 53–62 — réglages graphiques + règle de
/// vérité fiche 00).
///
/// <para>Position honnête : la végétation est l'un des réglages les plus LOURDS des mondes ouverts (beaucoup
/// de géométrie instanciée et de transparence alpha, charge CPU ET GPU) ; la baisser est un levier efficace
/// dans les scènes très végétalisées. Côté compétitif, un feuillage dense peut MASQUER un adversaire (prône
/// dans l'herbe), mais l'avantage de le baisser est INCERTAIN : beaucoup de jeux compétitifs imposent un
/// minimum côté serveur pour empêcher de « voir à travers » — ne comptez donc PAS sur une baisse pour révéler
/// un joueur caché. Hors goulot, c'est surtout cosmétique.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le gain dépend du goulot et se concentre sur
/// les scènes végétalisées, et l'avantage de visibilité compétitif n'est ni garanti ni universel (souvent
/// plafonné). Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Distinct de
/// <see cref="DrawDistanceAdvisor"/> (distance d'affichage des objets, levier CPU) et de
/// <see cref="ShadowQualityAdvisor"/> (ombres, levier GPU).</para>
/// </summary>
public static class FoliageQualityAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Gain dépendant du " +
        "goulot et concentré sur les scènes végétalisées, avantage compétitif incertain (souvent plafonné " +
        "côté serveur) : aucune promesse de FPS.";

    public static FoliageQualityAdvice Advise(
        FoliageQualityLevel level,
        bool performanceBound,
        UsageScenario scenario)
    {
        if (level == FoliageQualityLevel.Unknown)
        {
            return new FoliageQualityAdvice(FoliageQualityVerdict.UnknownCannotJudge, false,
                "Qualité de la végétation inconnue (non lue) : impossible de conseiller sans la valeur réelle." +
                Guidance);
        }

        if (performanceBound && level == FoliageQualityLevel.High)
        {
            return new FoliageQualityAdvice(FoliageQualityVerdict.LowerForBoundInOpenWorlds, true,
                "Système en goulot avec la végétation au maximum : c'est l'un des réglages les plus lourds des " +
                "mondes ouverts (géométrie instanciée, transparence, charge CPU et GPU). La baisser est un " +
                "levier efficace dans les scènes très végétalisées." + Guidance);
        }

        if (performanceBound && level == FoliageQualityLevel.Medium)
        {
            return new FoliageQualityAdvice(FoliageQualityVerdict.LowerableModest, false,
                "Système en goulot, végétation déjà en « Moyenne » : baisser encore apporte un gain plus " +
                "modeste. À envisager seulement si les zones très végétalisées chutent encore." + Guidance);
        }

        if (scenario == UsageScenario.Competitive && level == FoliageQualityLevel.High)
        {
            return new FoliageQualityAdvice(FoliageQualityVerdict.HighVisibilityCaveatOptional, false,
                "Végétation au maximum en compétition : un feuillage dense peut masquer un adversaire, mais " +
                "l'avantage de le baisser est INCERTAIN — beaucoup de jeux imposent un minimum côté serveur. " +
                "Ne comptez pas dessus pour révéler un joueur caché ; baisse optionnelle, selon votre confort " +
                "visuel." + Guidance);
        }

        if (level == FoliageQualityLevel.Low)
        {
            return new FoliageQualityAdvice(FoliageQualityVerdict.LowCosmeticRaiseIfHeadroom, false,
                "Végétation en « Basse » : c'est cosmétique. Vous pouvez remonter vers « Moyenne » si vous avez " +
                "de la marge et souhaitez des décors plus riches — ce n'est pas un réglage de performance." +
                Guidance);
        }

        return new FoliageQualityAdvice(FoliageQualityVerdict.ReasonableKeep, false,
            "Qualité de la végétation raisonnable dans ce contexte (pas de goulot, hors compétition " +
            "exigeante) : à garder selon votre goût." + Guidance);
    }
}
