namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Méthode de réflexions d'un jeu.</summary>
public enum ReflectionsMethod
{
    /// <summary>Réflexions désactivées.</summary>
    Off,
    /// <summary>Réflexions statiques / cubemap (bon marché).</summary>
    Cubemap,
    /// <summary>Réflexions en espace écran (SSR) — coût moyen, artefacts de bord d'écran.</summary>
    Ssr,
    /// <summary>Réflexions en lancer de rayons — les plus fidèles, les plus coûteuses.</summary>
    RayTraced
}

/// <summary>Verdict sur le réglage des réflexions.</summary>
public enum ReflectionsVerdict
{
    /// <summary>Réflexions en lancer de rayons + GPU goulot : repasser en SSR pour rendre du budget.</summary>
    LowerFromRayTracedExpensive,
    /// <summary>Réflexions en lancer de rayons + marge GPU : les plus fidèles, à garder.</summary>
    RayTracedKeepWithHeadroom,
    /// <summary>SSR : équilibre raisonnable, levier seulement modeste.</summary>
    SsrBalancedModestLever,
    /// <summary>Cubemap : bon marché, rien à récupérer ici.</summary>
    CubemapCheapFine,
    /// <summary>Désactivées : le moins cher ; activer SSR est optionnel sous marge GPU.</summary>
    OffOptionalEnable
}

/// <summary>Bilan du réglage des réflexions + conseil guidé.</summary>
public sealed record ReflectionsAdvice(
    ReflectionsVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le réglage RÉFLEXIONS d'un jeu — désactivées / cubemap / espace écran (SSR) /
/// lancer de rayons — selon la méthode et le fait d'être limité par le GPU en voulant plus d'images (spec
/// fiches 53–62 — réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête, du plus cher au moins cher :
/// <list type="bullet">
/// <item>Réflexions en lancer de rayons : les plus fidèles mais parmi les plus coûteuses — sous contrainte
/// GPU, repasser en SSR rend du budget tout en gardant des réflexions dynamiques.</item>
/// <item>SSR (espace écran) : coût moyen et équilibre raisonnable, avec des artefacts connus (les
/// réflexions disparaissent aux bords de l'écran) ; ce n'est qu'un levier MODESTE — couper d'abord les
/// ombres, le lancer de rayons ou la résolution.</item>
/// <item>Cubemap : bon marché, rien à récupérer ; activer SSR ajoute des réflexions dynamiques à coût
/// moyen si on a de la marge.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — les réflexions sont un levier GPU de coût
/// moyen (sauf le lancer de rayons, cher), pas le premier à couper. Guidé (options du jeu) ; l'application ne
/// modifie rien. Distinct du lancer de rayons en général (<see cref="RayTracingAdvisor"/>) ; couper d'abord
/// les gros leviers comme <see cref="ShadowQualityAdvisor"/>.</para>
/// </summary>
public static class ReflectionsAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) ; l'application ne modifie rien. Les réflexions sont un levier GPU de " +
        "coût moyen (le lancer de rayons excepté) : aucune promesse de FPS.";

    public static ReflectionsAdvice Advise(ReflectionsMethod method, bool gpuBoundWantsMoreFrames)
    {
        switch (method)
        {
            case ReflectionsMethod.RayTraced:
                return gpuBoundWantsMoreFrames
                    ? new ReflectionsAdvice(ReflectionsVerdict.LowerFromRayTracedExpensive, true,
                        "Réflexions en lancer de rayons sous contrainte GPU : c'est l'une des options de " +
                        "réflexions les plus coûteuses. Repassez en SSR (espace écran) pour rendre du budget " +
                        "GPU tout en gardant des réflexions dynamiques ; cubemap si vous en voulez encore plus." +
                        Guidance)
                    : new ReflectionsAdvice(ReflectionsVerdict.RayTracedKeepWithHeadroom, false,
                        "Réflexions en lancer de rayons avec de la marge GPU : ce sont les plus fidèles, " +
                        "gardez-les. Surveillez simplement la cadence si une scène charge davantage." + Guidance);

            case ReflectionsMethod.Ssr:
                return new ReflectionsAdvice(ReflectionsVerdict.SsrBalancedModestLever, false,
                    "Réflexions en espace écran (SSR) : équilibre raisonnable (réflexions dynamiques à coût " +
                    "moyen, avec des artefacts connus aux bords de l'écran). Ce n'est qu'un levier modeste — " +
                    "si vous manquez de budget GPU, coupez d'abord les ombres, le lancer de rayons ou la " +
                    "résolution." + Guidance);

            case ReflectionsMethod.Cubemap:
                return new ReflectionsAdvice(ReflectionsVerdict.CubemapCheapFine, false,
                    "Réflexions cubemap / statiques : c'est bon marché, rien à récupérer ici. Si vous avez de " +
                    "la marge et voulez des réflexions dynamiques, SSR les ajoute à coût moyen." + Guidance);

            default: // Off
                return new ReflectionsAdvice(ReflectionsVerdict.OffOptionalEnable, false,
                    "Réflexions désactivées : c'est le moins cher, rien à faire pour la cadence. Activer SSR " +
                    "est optionnel et ajoute des réflexions dynamiques à coût moyen si vous avez de la marge GPU." +
                    Guidance);
        }
    }
}
