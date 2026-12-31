namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'undervolting (sous-tension) du processeur ou du GPU.</summary>
public enum UndervoltVerdict
{
    /// <summary>Undervolt appliqué mais non validé en stabilité : le tester à fond.</summary>
    AppliedUntestedValidate,
    /// <summary>Undervolt appliqué et validé : bon état (plus frais/silencieux), le garder.</summary>
    AppliedValidatedFine,
    /// <summary>Pas d'undervolt mais throttling thermique observé : mesure légitime à envisager.</summary>
    ThrottlingConsiderUndervolt,
    /// <summary>Pas d'undervolt et pas de throttling : non nécessaire pour la performance, optionnel.</summary>
    NoThrottlingOptional
}

/// <summary>Bilan de l'undervolting + conseil guidé.</summary>
public sealed record UndervoltAdvice(
    UndervoltVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur l'undervolting (réduction de la tension à fréquence donnée,
/// CPU ou GPU), d'après l'observation d'un throttling THERMIQUE, le fait qu'un undervolt soit déjà appliqué et
/// sa validation en stabilité (spec section CPU/GPU/refroidissement + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Baisser la tension à fréquence égale réduit la TEMPÉRATURE et la consommation, ce qui peut diminuer
/// le throttling thermique et SOUTENIR les fréquences plus longtemps — donc améliorer les performances
/// SOUTENUES sur une machine limitée par la chaleur, ou simplement tourner plus frais/silencieux.</item>
/// <item>Ce n'est PAS un gain d'images magique : sur une machine qui n'est pas limitée thermiquement, cela
/// baisse surtout températures/consommation, pas la cadence.</item>
/// <item>RISQUE RÉEL : un undervolt trop agressif provoque de l'instabilité (plantages, artefacts, écran
/// noir). Il exige un test de stabilité sérieux (stress + jeux réels), s'applique progressivement et se
/// réinitialise (réversible). Chaque puce est différente.</item>
/// <item>Vérifier d'abord le refroidissement/flux d'air ; l'undervolt est une mesure AVANCÉE et optionnelle.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — l'undervolt n'aide la performance que si la
/// machine est limitée thermiquement ; sinon il ne touche que températures/consommation/bruit. L'application
/// n'applique rien (BIOS / courbe tension-fréquence du logiciel GPU) : elle guide. Distinct de
/// <see cref="ThermalHeadroomAssessor"/> (mesure de la marge thermique) et de
/// <see cref="PowerThrottlingAdvisor"/> (limitation de puissance Windows, EcoQoS). Mesure réversible ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class UndervoltAdvisor
{
    private const string Guidance =
        " Mesure AVANCÉE, guidée et réversible (BIOS pour le CPU, courbe tension-fréquence du logiciel GPU) ; " +
        "l'application n'applique rien, elle guide. À valider par un test de stabilité sérieux ; revenir à la " +
        "tension d'origine au moindre plantage/artefact. Aide la performance seulement si la machine est " +
        "limitée thermiquement : aucune promesse de FPS.";

    public static UndervoltAdvice Advise(
        bool thermalThrottlingObserved, bool undervoltApplied, bool stabilityTested)
    {
        if (undervoltApplied)
        {
            if (!stabilityTested)
            {
                return new UndervoltAdvice(UndervoltVerdict.AppliedUntestedValidate, true,
                    "Un undervolt est appliqué mais n'a pas été validé en stabilité : testez-le à fond (stress " +
                    "test ET jeux réels sur la durée). Un undervolt instable provoque plantages et artefacts ; " +
                    "remontez légèrement la tension au moindre problème." + Guidance);
            }

            return new UndervoltAdvice(UndervoltVerdict.AppliedValidatedFine, false,
                "Undervolt appliqué et validé en stabilité : bon état — la machine tourne plus fraîche et plus " +
                "silencieuse, avec moins de throttling. Gardez-le ; revérifiez la stabilité après une mise à " +
                "jour de BIOS ou de pilote." + Guidance);
        }

        if (thermalThrottlingObserved)
        {
            return new UndervoltAdvice(UndervoltVerdict.ThrottlingConsiderUndervolt, true,
                "Pas d'undervolt et throttling thermique observé : l'undervolting est une mesure légitime " +
                "(avancée) pour baisser la température à fréquence égale et réduire le throttling. Vérifiez " +
                "d'abord le refroidissement/flux d'air, puis appliquez progressivement et testez la stabilité ; " +
                "c'est réversible." + Guidance);
        }

        return new UndervoltAdvice(UndervoltVerdict.NoThrottlingOptional, false,
            "Pas d'undervolt et aucun throttling thermique observé : l'undervolting n'est pas nécessaire pour " +
            "la performance ici. Il ne ferait que baisser températures/consommation/bruit (optionnel, avancé), " +
            "sans gain de cadence à attendre." + Guidance);
    }
}
