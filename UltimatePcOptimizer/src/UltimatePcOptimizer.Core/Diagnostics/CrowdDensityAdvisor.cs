namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de densité de foule / personnages non joueurs (PNJ) en jeu.</summary>
public enum CrowdDensityLevel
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

/// <summary>Verdict sur la densité de foule / de PNJ.</summary>
public enum CrowdDensityVerdict
{
    /// <summary>CPU goulot + Haute : levier CPU efficace dans les scènes de ville animées.</summary>
    LowerForCpuBoundInCrowds,
    /// <summary>CPU goulot + Moyenne : baisse possible mais modeste.</summary>
    LowerableModest,
    /// <summary>Basse : immersion/cosmétique, remonter seulement si marge CPU.</summary>
    LowImmersionRaiseIfHeadroom,
    /// <summary>Niveau raisonnable dans le contexte : à garder.</summary>
    ReasonableKeep,
    /// <summary>Niveau inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de la densité de foule / de PNJ + conseil guidé.</summary>
public sealed record CrowdDensityAdvice(
    CrowdDensityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la DENSITÉ DE FOULE / DE PNJ en jeu (nombre de personnages non joueurs peuplant une
/// ville ou une scène animée) — d'après le niveau (Basse / Moyenne / Haute / Inconnu) et le fait d'être
/// CPU-goulot (spec fiches 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : à la différence de la plupart des réglages « graphiques » qui pèsent sur le GPU,
/// la densité de foule est un levier à dominante CPU — chaque PNJ ajoute de l'IA, de l'animation et des
/// appels de rendu. C'est dans les scènes de VILLE ANIMÉES (mondes ouverts) que les images chutent, donc le
/// baisser cible précisément ces à-coups plutôt que d'apporter un gain plat. Hors goulot CPU, c'est surtout
/// une affaire d'immersion : inutile de baisser, inutile de pousser au-delà de ce que le processeur
/// encaisse.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le gain dépend du goulot CPU et se concentre
/// sur les scènes peuplées ; c'est surtout pertinent en monde ouvert (les jeux compétitifs n'ont en général
/// pas de foule). Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Complète
/// <see cref="DrawDistanceAdvisor"/> (distance d'affichage, autre levier CPU) sur l'axe du nombre d'acteurs,
/// et diffère de <see cref="ParticleQualityAdvisor"/> (effets, à dominante GPU).</para>
/// </summary>
public static class CrowdDensityAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) et réversible ; l'application oriente seulement. Gain dépendant du " +
        "goulot CPU et concentré sur les scènes peuplées : aucune promesse de FPS.";

    public static CrowdDensityAdvice Advise(CrowdDensityLevel level, bool cpuBound)
    {
        if (level == CrowdDensityLevel.Unknown)
        {
            return new CrowdDensityAdvice(CrowdDensityVerdict.UnknownCannotJudge, false,
                "Densité de foule inconnue (non lue) : impossible de conseiller sans la valeur réelle." +
                Guidance);
        }

        if (cpuBound && level == CrowdDensityLevel.High)
        {
            return new CrowdDensityAdvice(CrowdDensityVerdict.LowerForCpuBoundInCrowds, true,
                "CPU en goulot avec une foule au maximum : chaque PNJ ajoute de l'IA, de l'animation et des " +
                "appels de rendu. Baisser la densité de foule est un levier CPU efficace dans les scènes de " +
                "ville animées." + Guidance);
        }

        if (cpuBound && level == CrowdDensityLevel.Medium)
        {
            return new CrowdDensityAdvice(CrowdDensityVerdict.LowerableModest, false,
                "CPU en goulot, densité de foule déjà en « Moyenne » : baisser encore apporte un gain plus " +
                "modeste. À envisager seulement si les zones très peuplées chutent encore." + Guidance);
        }

        if (level == CrowdDensityLevel.Low)
        {
            return new CrowdDensityAdvice(CrowdDensityVerdict.LowImmersionRaiseIfHeadroom, false,
                "Densité de foule en « Basse » : les rues paraissent vides, c'est une affaire d'immersion. " +
                "Vous pouvez remonter si vous avez de la marge CPU — ce n'est pas un réglage de performance." +
                Guidance);
        }

        return new CrowdDensityAdvice(CrowdDensityVerdict.ReasonableKeep, false,
            "Densité de foule raisonnable dans ce contexte (pas de goulot CPU) : à garder selon votre goût." +
            Guidance);
    }
}
