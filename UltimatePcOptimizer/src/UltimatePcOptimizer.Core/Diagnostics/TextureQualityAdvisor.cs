namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le réglage qualité des textures.</summary>
public enum TextureQualityVerdict
{
    /// <summary>VRAM insuffisante : baisser la qualité des textures jusqu'à ce qu'elles tiennent.</summary>
    LowerUntilFits,
    /// <summary>Marge VRAM et textures non au maximum : les monter, c'est quasi gratuit sur la cadence.</summary>
    RaiseForFreeVisuals,
    /// <summary>Textures au maximum et tenant dans la VRAM : idéal, rien à faire.</summary>
    MaxedAndFitsIdeal
}

/// <summary>Bilan de la qualité des textures + conseil guidé.</summary>
public sealed record TextureQualityAdvice(
    TextureQualityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le réglage QUALITÉ DES TEXTURES d'un jeu — qui fixe la résolution des textures —
/// d'après le fait que la VRAM soit insuffisante (pop-in / saccades observés) et que le réglage soit déjà au
/// maximum (spec fiches 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête, à rebours des autres réglages graphiques : la qualité des textures consomme
/// surtout de la VRAM, PAS du calcul GPU.
/// <list type="bullet">
/// <item>Tant qu'il reste de la VRAM, monter les textures est QUASI GRATUIT sur la cadence — c'est le
/// meilleur gain visuel « gratuit » (contrairement aux ombres, au lancer de rayons, etc. qui coûtent du
/// calcul).</item>
/// <item>Si la VRAM est insuffisante, des textures trop hautes provoquent du pop-in, des saccades et des
/// chutes d'images (les textures sont échangées depuis la RAM/le disque). Il faut alors les baisser jusqu'à
/// ce qu'elles tiennent.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — ce n'est PAS un réglage « à baisser pour
/// gagner des images » comme les autres : on ne le baisse QUE si la VRAM manque, et on le monte quand elle le
/// permet. Guidé (options du jeu) ; l'application ne modifie rien. À mettre en regard de la marge VRAM mesurée
/// par <see cref="VramHeadroomAdvisor"/>.</para>
/// </summary>
public static class TextureQualityAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) ; l'application ne modifie rien. La qualité des textures dépend de la " +
        "VRAM, pas du calcul GPU : aucune promesse de FPS.";

    public static TextureQualityAdvice Advise(bool vramLimited, bool atMaxTextureSetting)
    {
        if (vramLimited)
        {
            return new TextureQualityAdvice(TextureQualityVerdict.LowerUntilFits, true,
                "VRAM insuffisante pour la qualité de textures actuelle : pop-in, saccades et chutes d'images " +
                "car les textures sont échangées depuis la RAM/le disque. Baissez la qualité des textures (un " +
                "cran à la fois) jusqu'à ce qu'elles tiennent dans la VRAM — c'est le vrai correctif ici." +
                Guidance);
        }

        if (!atMaxTextureSetting)
        {
            return new TextureQualityAdvice(TextureQualityVerdict.RaiseForFreeVisuals, true,
                "Il reste de la marge VRAM et les textures ne sont pas au maximum : montez-les. C'est quasi " +
                "gratuit sur la cadence (ça consomme de la VRAM, pas du calcul GPU) et c'est le meilleur gain " +
                "visuel « gratuit » tant que la VRAM suit." + Guidance);
        }

        return new TextureQualityAdvice(TextureQualityVerdict.MaxedAndFitsIdeal, false,
            "Textures au maximum et tenant dans la VRAM : c'est l'idéal, rien à faire. Surveillez simplement " +
            "la marge VRAM si vous montez la résolution ou ajoutez des mods de textures." + Guidance);
    }
}
