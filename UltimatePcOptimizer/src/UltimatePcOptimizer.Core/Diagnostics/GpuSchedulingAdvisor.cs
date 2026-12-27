namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la planification GPU accélérée par le matériel (HAGS).</summary>
public enum GpuSchedulingVerdict
{
    /// <summary>Réglage indisponible (GPU/pilote non pris en charge) : rien à faire.</summary>
    NotSupportedNothingToDo,
    /// <summary>Pris en charge, désactivé, génération d'images utilisée : activation recommandée.</summary>
    FrameGenEnableRecommended,
    /// <summary>Pris en charge, activé, génération d'images utilisée : adapté.</summary>
    EnabledForFrameGenFine,
    /// <summary>Pris en charge, activé, sans génération d'images : effet faible, à garder/tester.</summary>
    EnabledTestDriven,
    /// <summary>Pris en charge, désactivé, sans génération d'images : optionnel, à tester.</summary>
    OffTestDrivenOptional
}

/// <summary>Bilan de la planification GPU accélérée + conseil guidé.</summary>
public sealed record GpuSchedulingAdvice(
    GpuSchedulingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon test-driven, sur la « Planification du processeur graphique accélérée par le
/// matériel » (HAGS, réglage graphique de Windows), d'après sa prise en charge (GPU + pilote), son état actuel
/// et le recours à une génération d'images GPU (spec fiche 23/graphismes + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le réglage exige un GPU et un pilote WDDM récents et un REDÉMARRAGE pour s'appliquer.</item>
/// <item>L'effet est FAIBLE et dépend du système : il laisse le GPU gérer son ordonnancement et peut réduire
/// légèrement la charge CPU/latence sur certaines configs, être neutre ou légèrement négatif sur d'autres.
/// Ce n'est PAS un gain d'images garanti.</item>
/// <item>Il est surtout pertinent pour la génération d'images GPU (certaines l'exigent ou en profitent).</item>
/// <item>Hors ce cas, l'approche est l'essai : garder si tout va bien, tester sans en cas de saccade/régression.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — effet faible, dépendant du matériel, non
/// garanti. Le changement n'est RECOMMANDÉ que lorsqu'une génération d'images l'attend ; sinon c'est optionnel
/// et à tester. Distinct de <see cref="FrameGenerationAdvisor"/> (la fonction de génération d'images
/// elle-même) : ici le réglage de planification GPU. Réglage guidé et réversible (redémarrage requis) ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class GpuSchedulingAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (Paramètres → Affichage → Graphismes → Paramètres graphiques par défaut ; " +
        "redémarrage requis) ; l'application ne modifie rien. Effet faible et dépendant du matériel, non " +
        "garanti : aucune promesse de FPS.";

    public static GpuSchedulingAdvice Advise(bool supported, bool enabled, bool usesFrameGeneration)
    {
        if (!supported)
        {
            return new GpuSchedulingAdvice(GpuSchedulingVerdict.NotSupportedNothingToDo, false,
                "La planification GPU accélérée par le matériel n'est pas disponible (GPU ou pilote non pris en " +
                "charge) : rien à faire." + Guidance);
        }

        if (usesFrameGeneration)
        {
            if (!enabled)
            {
                return new GpuSchedulingAdvice(GpuSchedulingVerdict.FrameGenEnableRecommended, true,
                    "Vous utilisez une génération d'images GPU, qui profite de (ou exige) la planification GPU " +
                    "accélérée par le matériel, actuellement désactivée : l'activer est raisonnable." + Guidance);
            }

            return new GpuSchedulingAdvice(GpuSchedulingVerdict.EnabledForFrameGenFine, false,
                "Planification GPU accélérée activée et génération d'images GPU utilisée : c'est le réglage " +
                "adapté, rien à changer." + Guidance);
        }

        if (enabled)
        {
            return new GpuSchedulingAdvice(GpuSchedulingVerdict.EnabledTestDriven, false,
                "Planification GPU accélérée activée, sans génération d'images : l'effet est faible et dépend du " +
                "système. Vous pouvez la garder ; si vous constatez des saccades ou une régression, testez sans. " +
                "Ce n'est pas un gain garanti." + Guidance);
        }

        return new GpuSchedulingAdvice(GpuSchedulingVerdict.OffTestDrivenOptional, false,
            "Planification GPU accélérée disponible mais désactivée, sans génération d'images : l'activer peut " +
            "réduire légèrement la charge CPU/latence sur certaines configs, être neutre ou légèrement négatif " +
            "sur d'autres. C'est optionnel : testez avec et sans, gardez ce qui va le mieux." + Guidance);
    }
}
