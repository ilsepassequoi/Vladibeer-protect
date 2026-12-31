namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Réglage « Qualité du filtrage de texture » du pilote graphique.</summary>
public enum TextureFilteringQuality
{
    /// <summary>Haute qualité : image maximale.</summary>
    HighQuality,
    /// <summary>Qualité : défaut sain des pilotes.</summary>
    Quality,
    /// <summary>Performance : légère baisse d'image.</summary>
    Performance,
    /// <summary>Haute performance : baisse d'image visible pour un gain quasi nul.</summary>
    HighPerformance
}

/// <summary>Verdict sur la qualité du filtrage de texture.</summary>
public enum TextureFilteringVerdict
{
    /// <summary>Haute qualité : excellent, coût négligeable.</summary>
    HighQualityExcellent,
    /// <summary>Qualité : défaut sain.</summary>
    QualityHealthyDefault,
    /// <summary>Performance : petit compromis, retour conseillé.</summary>
    PerformanceMinorTradeoff,
    /// <summary>Haute performance : quasi-placebo, retour conseillé.</summary>
    HighPerformancePlacebo
}

/// <summary>Bilan du filtrage de texture + conseil guidé.</summary>
public sealed record TextureFilteringAdvice(
    TextureFilteringVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon anti-surcote, sur le réglage « Qualité du filtrage de texture » du pilote
/// graphique (NVIDIA : « Qualité du filtrage de texture » ; AMD : « Qualité du filtrage de surface »), d'après
/// le mode choisi (spec fiche 00 — anti-placebo/anti-surcote, pilote graphique).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Sur les GPU modernes, le filtrage anisotrope et le filtrage de texture coûtent très peu : abaisser la
/// qualité du filtrage ne change la cadence que de façon négligeable.</item>
/// <item>En revanche, « Performance »/« Haute performance » dégradent l'image (scintillement au loin, textures
/// plus molles). Baisser ce réglage pour « gagner des images » est donc un quasi-placebo qui coûte surtout en
/// netteté.</item>
/// <item>« Qualité » est le défaut sain ; « Haute qualité » va un cran plus loin pour un coût négligeable.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le compromis porte sur l'IMAGE, pas sur une
/// cadence garantie. Le changement n'est suggéré que pour « Performance »/« Haute performance » (retour vers
/// « Qualité »). Réglage guidé (panneau du pilote graphique, réversible) ; l'application ne modifie rien.
/// Entrée énumérée toujours valide.</para>
/// </summary>
public static class TextureFilteringAdvisor
{
    private const string Guidance =
        " Réglage guidé (panneau du pilote graphique, réversible) ; l'application ne modifie rien. Le compromis " +
        "porte sur l'image, pas sur la cadence : aucune promesse de FPS.";

    public static TextureFilteringAdvice Advise(TextureFilteringQuality quality)
    {
        switch (quality)
        {
            case TextureFilteringQuality.HighQuality:
                return new TextureFilteringAdvice(TextureFilteringVerdict.HighQualityExcellent, false,
                    "Filtrage de texture en « Haute qualité » : image maximale pour un coût négligeable sur un " +
                    "GPU moderne. Rien à changer (c'est un cran au-dessus du défaut, tout aussi valable)." +
                    Guidance);

            case TextureFilteringQuality.Quality:
                return new TextureFilteringAdvice(TextureFilteringVerdict.QualityHealthyDefault, false,
                    "Filtrage de texture en « Qualité » : c'est le défaut sain des pilotes, bon équilibre, rien " +
                    "à changer." + Guidance);

            case TextureFilteringQuality.Performance:
                return new TextureFilteringAdvice(TextureFilteringVerdict.PerformanceMinorTradeoff, true,
                    "Filtrage de texture en « Performance » : léger scintillement au loin et textures un peu " +
                    "plus molles, pour une différence de cadence négligeable sur un GPU moderne. Revenir à " +
                    "« Qualité » redonne une meilleure image sans coût réel." + Guidance);

            default: // HighPerformance
                return new TextureFilteringAdvice(TextureFilteringVerdict.HighPerformancePlacebo, true,
                    "Filtrage de texture en « Haute performance » : baisse d'image VISIBLE (scintillement, " +
                    "textures molles) pour un gain de cadence quasi nul — c'est un quasi-placebo. Revenir à " +
                    "« Qualité » est conseillé ; le filtrage anisotrope est presque gratuit sur un GPU moderne." +
                    Guidance);
        }
    }
}
