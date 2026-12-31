namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur un overclock GPU manuel (fréquence cœur/mémoire).</summary>
public enum GpuOverclockVerdict
{
    /// <summary>Pas d'overclock manuel : si l'on veut régler, lever la limite de puissance d'abord.</summary>
    NoOverclockTuningGuidance,
    /// <summary>Overclock appliqué mais non validé : le tester en stabilité (risque réel).</summary>
    AppliedUntestedValidate,
    /// <summary>Overclock appliqué et validé : correct, mais gains modestes ; l'undervolt est une piste.</summary>
    AppliedValidatedModestGains
}

/// <summary>Bilan d'un overclock GPU + conseil guidé.</summary>
public sealed record GpuOverclockAdvice(
    GpuOverclockVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-OVERHYPE, sur l'OVERCLOCK GPU manuel (décalage de fréquence cœur/mémoire),
/// d'après qu'un overclock soit appliqué et validé en stabilité (spec fiche 50 — GPU/refroidissement + règle de
/// vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>C'est une VRAIE technique (pas un placebo), mais les gains sont en général MODESTES (quelques pour
/// cent) et NON garantis : les GPU modernes montent déjà agressivement en fréquence (GPU Boost / algorithme
/// AMD), la marge est donc limitée.</item>
/// <item>Elle exige un TEST DE STABILITÉ : un overclock instable provoque des artefacts, des plantages de
/// pilote (TDR) ou des écrans noirs ; un overclock mémoire poussé AU-DELÀ de la correction d'erreurs donne un
/// RENDEMENT NÉGATIF (les retransmissions ralentissent).</item>
/// <item>Lever d'abord la LIMITE DE PUISSANCE (power limit) est souvent plus efficace qu'un décalage de
/// fréquence si la carte est limitée en puissance — au prix de chaleur/bruit/consommation.</item>
/// <item>L'UNDERVOLTING (voir le conseil dédié) offre souvent des fréquences soutenues comparables avec MOINS
/// de chaleur : fréquemment une meilleure piste que l'overclock brut.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. Réglage AVANCÉ, opt-in et réversible ;
/// l'application n'applique rien et se contente de guider. Distinct de <see cref="UndervoltAdvisor"/> (baisse
/// de tension, meilleure piste thermique) et de <see cref="ThermalHeadroomAssessor"/> (mesure de la marge
/// thermique).</para>
/// </summary>
public static class GpuOverclockAdvisor
{
    private const string Guidance =
        " Réglage avancé, opt-in et réversible (logiciel GPU) ; l'application n'applique rien et guide " +
        "seulement. Aucune promesse de FPS.";

    public static GpuOverclockAdvice Advise(bool overclockApplied, bool stabilityTested)
    {
        if (!overclockApplied)
        {
            return new GpuOverclockAdvice(GpuOverclockVerdict.NoOverclockTuningGuidance, false,
                "Pas d'overclock GPU manuel. Si vous voulez régler, levez d'abord la LIMITE DE PUISSANCE (plus " +
                "sûr et souvent plus efficace si la carte est limitée en puissance) et envisagez un UNDERVOLT " +
                "(fréquences soutenues avec moins de chaleur) ; un décalage de fréquence brut est optionnel et " +
                "les gains sont modestes, car le GPU monte déjà en fréquence tout seul." + Guidance);
        }

        if (!stabilityTested)
        {
            return new GpuOverclockAdvice(GpuOverclockVerdict.AppliedUntestedValidate, true,
                "Overclock GPU appliqué mais non validé : testez-le en stabilité (charge prolongée + jeux " +
                "réels, recherche d'artefacts). Un overclock instable provoque artefacts, plantages de pilote " +
                "(TDR) ou écrans noirs, et un overclock mémoire trop poussé donne un rendement NÉGATIF. " +
                "Réduisez le décalage au moindre souci." + Guidance);
        }

        return new GpuOverclockAdvice(GpuOverclockVerdict.AppliedValidatedModestGains, false,
            "Overclock GPU appliqué et validé en stabilité : correct, gardez-le. Gardez en tête que les gains " +
            "restent modestes et non garantis (le GPU monte déjà agressivement en fréquence) ; un undervolt " +
            "pourrait offrir des fréquences soutenues comparables avec moins de chaleur." + Guidance);
    }
}
