using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le suréchantillonnage (DSR / DLDSR / VSR).</summary>
public enum DownsamplingVerdict
{
    /// <summary>Désactivé, en compétition : choix correct (priorité aux images).</summary>
    OffCompetitiveCorrect,
    /// <summary>Désactivé, marge GPU disponible : option d'image possible.</summary>
    OffHeadroomCouldImproveImage,
    /// <summary>Désactivé, sans marge GPU : garder désactivé.</summary>
    OffNoHeadroomKeep,
    /// <summary>Activé, en compétition : coûte des performances, à reconsidérer.</summary>
    OnCompetitiveReconsider,
    /// <summary>Activé, avec marge GPU : choix d'image raisonnable.</summary>
    OnWithHeadroomReasonable,
    /// <summary>Activé, sans marge GPU : coûte des images, à alléger.</summary>
    OnNoHeadroomCosting
}

/// <summary>Bilan du suréchantillonnage + conseil guidé.</summary>
public sealed record DownsamplingAdvice(
    DownsamplingVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le SURÉCHANTILLONNAGE — rendre le jeu à une résolution AU-DESSUS de la native de
/// l'écran puis réduire l'image à la dalle : DSR / DLDSR (NVIDIA), VSR (AMD) — d'après son état, la marge GPU
/// disponible et le scénario (spec fiche 23/20 — affichage/GPU + règle de vérité fiche 00). C'est l'INVERSE de
/// la reconstruction : ici on paie en performance pour gagner en NETTETÉ.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le suréchantillonnage améliore l'image (anticrénelage, netteté) mais COÛTE des performances : plus de
/// charge GPU, moins d'images. C'est une fonction d'IMAGE, pas de performance.</item>
/// <item>DLDSR (version à apprentissage profond) donne une netteté comparable avec un facteur plus bas — donc
/// un coût moindre — que le DSR classique.</item>
/// <item>Pertinent quand il y a de la MARGE GPU (jeux plus légers ou anciens, GPU costaud sur un objectif de
/// rafraîchissement modeste) ; à éviter en compétition où l'on vise le maximum d'images.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est un compromis image/performance, et
/// l'effet est un COÛT, pas un gain de cadence. Le changement n'est suggéré que là où ce coût contrarie
/// l'usage (en compétition, ou sans marge GPU). Distinct de <see cref="UpscalingAdvisor"/> (reconstruction VERS
/// LE HAUT, pour la performance) et de <see cref="ResolutionScalingAdvisor"/> (résolution de rendu en %).
/// Réglage guidé (NVIDIA App / logiciel AMD + choix de la résolution en jeu) ; l'application ne modifie
/// rien.</para>
/// </summary>
public static class DownsamplingAdvisor
{
    private const string Guidance =
        " Réglage guidé (NVIDIA App / logiciel AMD, puis choix de la résolution en jeu), réversible ; " +
        "l'application ne modifie rien. Le sujet est un compromis image/performance, pas un gain de cadence : " +
        "aucune promesse de FPS.";

    private const string DldsrNote =
        " Astuce honnête : le DLDSR offre une netteté comparable à un facteur plus bas, donc moins coûteux que " +
        "le DSR classique.";

    public static DownsamplingAdvice Advise(bool downsamplingActive, bool gpuHasHeadroom, UsageScenario scenario)
    {
        bool competitive = scenario is UsageScenario.Competitive;

        if (!downsamplingActive)
        {
            if (competitive)
            {
                return new DownsamplingAdvice(DownsamplingVerdict.OffCompetitiveCorrect, false, scenario,
                    "Suréchantillonnage désactivé en usage compétitif : c'est le bon choix, la priorité va au " +
                    "maximum d'images et à la latence, pas à la netteté." + Guidance);
            }

            if (gpuHasHeadroom)
            {
                return new DownsamplingAdvice(DownsamplingVerdict.OffHeadroomCouldImproveImage, false, scenario,
                    "Suréchantillonnage désactivé alors qu'il reste de la marge GPU : vous pouvez, si vous le " +
                    "souhaitez, l'activer pour une image plus nette (anticrénelage) — c'est optionnel et cela " +
                    "consommera cette marge, pas un gain de performance." + DldsrNote + Guidance);
            }

            return new DownsamplingAdvice(DownsamplingVerdict.OffNoHeadroomKeep, false, scenario,
                "Suréchantillonnage désactivé et pas de marge GPU : gardez-le désactivé — l'activer coûterait " +
                "des images sans que le GPU puisse l'absorber." + Guidance);
        }

        if (competitive)
        {
            return new DownsamplingAdvice(DownsamplingVerdict.OnCompetitiveReconsider, true, scenario,
                "Suréchantillonnage actif en usage compétitif : il coûte des performances pour de la netteté, " +
                "au détriment des images et de la latence que vous recherchez. Envisagez de le désactiver pour " +
                "la compétition." + DldsrNote + Guidance);
        }

        if (gpuHasHeadroom)
        {
            return new DownsamplingAdvice(DownsamplingVerdict.OnWithHeadroomReasonable, false, scenario,
                "Suréchantillonnage actif avec de la marge GPU : c'est un choix d'image raisonnable, la marge " +
                "absorbe le surcoût. Rien a changer si l'image vous convient." + DldsrNote + Guidance);
        }

        return new DownsamplingAdvice(DownsamplingVerdict.OnNoHeadroomCosting, true, scenario,
            "Suréchantillonnage actif sans marge GPU : il vous coûte des images pour de la netteté. Si le jeu " +
            "est lourd, baissez le facteur (ou passez au DLDSR) voire désactivez-le." + DldsrNote + Guidance);
    }
}
