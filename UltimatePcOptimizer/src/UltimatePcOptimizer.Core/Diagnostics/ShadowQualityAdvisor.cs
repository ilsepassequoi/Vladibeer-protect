namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de qualité des ombres d'un jeu.</summary>
public enum ShadowQualityLevel
{
    /// <summary>Ombres désactivées.</summary>
    Off,
    /// <summary>Qualité basse.</summary>
    Low,
    /// <summary>Qualité moyenne.</summary>
    Medium,
    /// <summary>Qualité haute.</summary>
    High,
    /// <summary>Qualité ultra.</summary>
    Ultra
}

/// <summary>Verdict sur la qualité des ombres.</summary>
public enum ShadowQualityVerdict
{
    /// <summary>GPU goulot + Ultra : descendre à Haute (plus gros gain, perte visuelle minime).</summary>
    LowerFromUltraBigRecovery,
    /// <summary>GPU goulot + Haute : descendre à Moyenne aide (perte visuelle modérée).</summary>
    LowerFromHighModest,
    /// <summary>GPU goulot + déjà Moyenne/Basse/Désactivé : pas le gros levier, chercher ailleurs.</summary>
    AlreadyLowLookElsewhere,
    /// <summary>Ultra hors chasse aux images : rendements décroissants, Haute quasi identique.</summary>
    UltraDiminishingReturns,
    /// <summary>Haute/Moyenne sans contrainte : bon équilibre, garder.</summary>
    BalancedKeep,
    /// <summary>Basse/Désactivé sans contrainte : rendu plat / scintillant, à remonter au goût.</summary>
    LowLooksFlatOptionalRaise
}

/// <summary>Bilan de la qualité des ombres + conseil guidé.</summary>
public sealed record ShadowQualityAdvice(
    ShadowQualityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le réglage QUALITÉ DES OMBRES d'un jeu — souvent l'un des réglages graphiques les
/// plus coûteux (résolution des cartes d'ombres, nombre de cascades, distance) — d'après le niveau actuel et
/// le fait d'être limité par le GPU en voulant plus d'images (spec fiches 53–62 — réglages graphiques + règle
/// de vérité fiche 00).
///
/// <para>Position honnête : les ombres pèsent lourd (GPU, et parfois CPU pour le calcul des cascades), et le
/// palier Ultra a des rendements DÉCROISSANTS — descendre d'Ultra à Haute rend souvent le plus de budget pour
/// une perte visuelle à peine perceptible. Plus bas (Moyenne → Basse) la perte devient visible (ombres plus
/// courtes/molles), et Désactivé rend le rendu plat et peut scintiller.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée — c'est un arbitrage qualité/coût ;
/// baisser rend du budget GPU au prix de l'image, et sur un niveau déjà modeste ce n'est plus le gros levier.
/// Guidé (options du jeu) ; l'application ne modifie rien. Les ombres par lancer de rayons sont un sujet
/// distinct et bien plus coûteux (voir <see cref="RayTracingAdvisor"/>) ; pour garder un niveau élevé sous
/// contrainte, voir la reconstruction <see cref="UpscalingAdvisor"/>.</para>
/// </summary>
public static class ShadowQualityAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) ; l'application ne modifie rien. C'est un arbitrage qualité/coût, " +
        "sans promesse de FPS.";

    public static ShadowQualityAdvice Advise(ShadowQualityLevel level, bool gpuBoundWantsMoreFrames)
    {
        if (gpuBoundWantsMoreFrames)
        {
            return level switch
            {
                ShadowQualityLevel.Ultra => new ShadowQualityAdvice(
                    ShadowQualityVerdict.LowerFromUltraBigRecovery, true,
                    "GPU limitant et vous voulez plus d'images : descendez les ombres d'Ultra à Haute. C'est " +
                    "souvent le plus gros gain de budget pour une perte visuelle à peine perceptible (le palier " +
                    "Ultra a des rendements décroissants)." + Guidance),

                ShadowQualityLevel.High => new ShadowQualityAdvice(
                    ShadowQualityVerdict.LowerFromHighModest, true,
                    "GPU limitant : descendre les ombres de Haute à Moyenne aide encore, au prix d'une perte " +
                    "visuelle modérée (ombres plus courtes et plus molles). Arbitrage, pas un gain magique." +
                    Guidance),

                _ => new ShadowQualityAdvice(
                    ShadowQualityVerdict.AlreadyLowLookElsewhere, false,
                    "GPU limitant mais les ombres sont déjà à un niveau modeste : ce n'est plus le gros " +
                    "levier. Regardez plutôt la résolution de rendu, la reconstruction (DLSS/FSR) ou d'autres " +
                    "effets lourds." + Guidance)
            };
        }

        return level switch
        {
            ShadowQualityLevel.Ultra => new ShadowQualityAdvice(
                ShadowQualityVerdict.UltraDiminishingReturns, false,
                "Ombres en Ultra sans contrainte de cadence : sachez que ce palier coûte cher pour des gains " +
                "subtils — Haute est quasi identique à l'œil. Gardez Ultra tant que la cadence reste " +
                "confortable, sinon Haute est le premier réglage à baisser." + Guidance),

            ShadowQualityLevel.High or ShadowQualityLevel.Medium => new ShadowQualityAdvice(
                ShadowQualityVerdict.BalancedKeep, false,
                "Qualité des ombres équilibrée (Haute/Moyenne) : bon compromis qualité/coût, gardez-la." +
                Guidance),

            _ => new ShadowQualityAdvice(
                ShadowQualityVerdict.LowLooksFlatOptionalRaise, false,
                "Ombres basses ou désactivées : le rendu paraît plat et peut scintiller. Si vous avez du " +
                "budget et aimez le relief, remontez à Moyenne ou Haute — c'est un choix de goût, pas une " +
                "correction." + Guidance)
        };
    }
}
