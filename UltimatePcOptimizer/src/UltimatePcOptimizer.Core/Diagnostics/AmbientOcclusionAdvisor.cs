namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Méthode d'occlusion ambiante d'un jeu.</summary>
public enum AmbientOcclusionMethod
{
    /// <summary>Désactivée.</summary>
    Off,
    /// <summary>SSAO : espace écran, bon marché, un peu grossier.</summary>
    Ssao,
    /// <summary>HBAO / GTAO : espace écran, meilleur rendu pour un petit surcoût.</summary>
    Hbao,
    /// <summary>RTAO : occlusion par lancer de rayons, la plus réaliste mais coûteuse.</summary>
    Rtao
}

/// <summary>Verdict sur l'occlusion ambiante.</summary>
public enum AmbientOcclusionVerdict
{
    /// <summary>GPU goulot + RTAO : repasser à une méthode espace écran (HBAO/SSAO) bien moins coûteuse.</summary>
    LowerFromRtaoExpensive,
    /// <summary>GPU goulot + déjà espace écran : petit levier, couper les ombres/RT/résolution d'abord.</summary>
    ScreenSpaceSmallLever,
    /// <summary>GPU goulot + déjà désactivée : rien à récupérer ici.</summary>
    OffAlreadyMinimal,
    /// <summary>Désactivée sans contrainte : rendu plus plat, l'activer (SSAO/HBAO) ajoute du relief à peu de frais.</summary>
    OffFlatOptionalEnable,
    /// <summary>SSAO sans contrainte : correct ; HBAO/GTAO est plus propre pour un petit surcoût.</summary>
    SsaoFineConsiderHbao,
    /// <summary>HBAO/GTAO sans contrainte : bon équilibre, garder.</summary>
    GoodBalanceKeep,
    /// <summary>RTAO sans contrainte : le plus réaliste mais coûteux, garder avec marge GPU.</summary>
    RtaoBestButCostly
}

/// <summary>Bilan de l'occlusion ambiante + conseil guidé.</summary>
public sealed record AmbientOcclusionAdvice(
    AmbientOcclusionVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le réglage OCCLUSION AMBIANTE (SSAO / HBAO / GTAO / RTAO) d'un jeu — qui assombrit
/// les creux et les zones de contact pour donner du relief — d'après la méthode active et le fait d'être
/// limité par le GPU en voulant plus d'images (spec fiches 53–62 — réglages graphiques + règle de vérité
/// fiche 00).
///
/// <para>Position honnête : l'occlusion ambiante ajoute un relief subtil (ombres de contact) pour un coût
/// MODÉRÉ en espace écran — bien plus faible que les ombres dynamiques ou le lancer de rayons. C'est donc un
/// PETIT levier de performance : à qualité espace écran, la couper ne rend que peu de budget et aplatit
/// l'image ; mieux vaut d'abord baisser les ombres, le lancer de rayons ou la résolution. Seule la variante
/// RTAO (par lancer de rayons) est réellement coûteuse et mérite d'être abaissée en priorité sous contrainte.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un arbitrage relief/coût. Guidé
/// (options du jeu) ; l'application ne modifie rien. À mettre en regard des leviers plus gros :
/// <see cref="ShadowQualityAdvisor"/> (ombres) et <see cref="RayTracingAdvisor"/> (lancer de rayons, dont la
/// RTAO relève).</para>
/// </summary>
public static class AmbientOcclusionAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) ; l'application ne modifie rien. C'est un arbitrage relief/coût, " +
        "sans promesse de FPS.";

    public static AmbientOcclusionAdvice Advise(AmbientOcclusionMethod method, bool gpuBoundWantsMoreFrames)
    {
        if (gpuBoundWantsMoreFrames)
        {
            return method switch
            {
                AmbientOcclusionMethod.Rtao => new AmbientOcclusionAdvice(
                    AmbientOcclusionVerdict.LowerFromRtaoExpensive, true,
                    "GPU limitant et vous voulez plus d'images : la RTAO (par lancer de rayons) est coûteuse. " +
                    "Repassez à une méthode en espace écran (HBAO/GTAO, ou SSAO) — l'essentiel du relief pour " +
                    "une fraction du coût." + Guidance),

                AmbientOcclusionMethod.Off => new AmbientOcclusionAdvice(
                    AmbientOcclusionVerdict.OffAlreadyMinimal, false,
                    "GPU limitant mais l'occlusion ambiante est déjà désactivée : rien à récupérer ici. " +
                    "Cherchez le levier ailleurs (ombres, lancer de rayons, résolution de rendu)." + Guidance),

                _ => new AmbientOcclusionAdvice(
                    AmbientOcclusionVerdict.ScreenSpaceSmallLever, false,
                    "GPU limitant : votre occlusion ambiante est déjà en espace écran, à coût modéré. C'est un " +
                    "petit levier — coupez d'abord les ombres, le lancer de rayons ou la résolution ; la " +
                    "désactiver n'apporterait qu'un petit gain en aplatissant l'image." + Guidance)
            };
        }

        return method switch
        {
            AmbientOcclusionMethod.Off => new AmbientOcclusionAdvice(
                AmbientOcclusionVerdict.OffFlatOptionalEnable, false,
                "Occlusion ambiante désactivée : le rendu paraît plus plat (pas d'ombres de contact). " +
                "L'activer (SSAO, ou HBAO/GTAO) ajoute du relief à peu de frais si vous avez du budget — choix " +
                "de goût." + Guidance),

            AmbientOcclusionMethod.Ssao => new AmbientOcclusionAdvice(
                AmbientOcclusionVerdict.SsaoFineConsiderHbao, false,
                "SSAO active : correcte, mais un peu grossière. HBAO/GTAO rend des contacts plus propres pour " +
                "un petit surcoût si vous le souhaitez." + Guidance),

            AmbientOcclusionMethod.Hbao => new AmbientOcclusionAdvice(
                AmbientOcclusionVerdict.GoodBalanceKeep, false,
                "HBAO/GTAO active : bon équilibre relief/coût, gardez-la." + Guidance),

            _ => new AmbientOcclusionAdvice(
                AmbientOcclusionVerdict.RtaoBestButCostly, false,
                "RTAO active : l'occlusion la plus réaliste, mais coûteuse (lancer de rayons). Gardez-la tant " +
                "que la cadence reste confortable ; c'est le premier palier d'occlusion à redescendre si vous " +
                "manquez d'images." + Guidance)
        };
    }
}
