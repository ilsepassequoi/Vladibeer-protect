namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'état maximal du processeur du plan d'alimentation.</summary>
public enum MaximumProcessorStateVerdict
{
    /// <summary>Valeur hors plage (&lt; 0 ou &gt; 100) : impossible à juger.</summary>
    Unknown,
    /// <summary>100 % : pleine fréquence et turbo disponibles.</summary>
    Full100Optimal,
    /// <summary>Plafonné sur batterie : compromis autonomie/chaleur raisonnable.</summary>
    ReducedOnBatteryTradeoff,
    /// <summary>Plafonné sur secteur : limite réellement les performances, remonter à 100 %.</summary>
    ReducedOnAcRaiseForPerformance
}

/// <summary>Bilan de l'état maximal du processeur + conseil guidé.</summary>
public sealed record MaximumProcessorStateAdvice(
    MaximumProcessorStateVerdict Verdict,
    int MaximumPercent,
    bool OnBattery,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'« état maximal du processeur » du plan d'alimentation Windows (Options
/// d'alimentation → Gestion de l'alimentation du processeur), d'après le pourcentage réglé et la source
/// (secteur/batterie) (spec fiche 36 — plan d'alimentation + règle de vérité fiche 00).
///
/// <para>Position honnête — à l'inverse de l'état MINIMAL, abaisser l'état MAXIMAL coûte réellement des
/// performances :
/// <list type="bullet">
/// <item>100 % (défaut) : le processeur atteint sa pleine fréquence et son turbo sous charge — c'est ce qu'on
/// veut pour le bureau et le jeu.</item>
/// <item>En dessous de 100 % : la fréquence maximale est plafonnée (et le turbo désactivé sous un certain
/// seuil), ce qui RÉDUIT vraiment les performances. Certains l'abaissent volontairement pour limiter chaleur,
/// bruit ou consommation (portable contraint) : c'est un COMPROMIS assumé, pas un réglage de performance.</item>
/// <item>Sur batterie, un plafond réduit est un compromis autonomie/chaleur raisonnable ; sur secteur pour
/// jouer, on veut généralement 100 %.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée — il s'agit de ne pas brider la
/// fréquence maximale, un vrai compromis performance/chaleur, pas un « boost ». Le changement n'est suggéré
/// que pour un plafond sur SECTEUR. Distinct de <see cref="MinimumProcessorStateAdvisor"/> (plancher),
/// <see cref="PowerPlanAdvisor"/> (choix du schéma) et <see cref="CoreParkingAdvisor"/> (parcage des cœurs).
/// Réglage guidé et réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class MaximumProcessorStateAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (Options d'alimentation → Gestion de l'alimentation du processeur → État " +
        "maximal du processeur) ; l'application ne modifie rien. C'est un compromis performance/chaleur, pas un " +
        "boost : aucune promesse de FPS.";

    public static MaximumProcessorStateAdvice Advise(int maximumProcessorStatePercent, bool onBattery)
    {
        int pct = maximumProcessorStatePercent;

        if (pct < 0 || pct > 100)
        {
            return new MaximumProcessorStateAdvice(MaximumProcessorStateVerdict.Unknown, pct, onBattery, false,
                "Valeur d'état maximal du processeur hors plage (0–100 %) : impossible à juger." + Guidance);
        }

        if (pct == 100)
        {
            return new MaximumProcessorStateAdvice(MaximumProcessorStateVerdict.Full100Optimal, pct, onBattery, false,
                "État maximal du processeur à 100 % : la pleine fréquence et le turbo sont disponibles sous " +
                "charge. C'est le réglage voulu pour le bureau et le jeu ; rien à changer." + Guidance);
        }

        if (onBattery)
        {
            return new MaximumProcessorStateAdvice(MaximumProcessorStateVerdict.ReducedOnBatteryTradeoff, pct, onBattery, false,
                $"État maximal du processeur plafonné à {pct} % sur batterie : c'est un compromis " +
                "autonomie/chaleur raisonnable. Remontez-le à 100 % seulement quand vous avez besoin des pleines " +
                "performances sur batterie." + Guidance);
        }

        return new MaximumProcessorStateAdvice(MaximumProcessorStateVerdict.ReducedOnAcRaiseForPerformance, pct, onBattery, true,
            $"État maximal du processeur plafonné à {pct} % sur secteur : cela limite réellement la fréquence " +
            "maximale (et le turbo), donc les performances. Remontez-le à 100 % pour le bureau et le jeu, sauf si " +
            "vous l'avez abaissé délibérément pour la chaleur ou le bruit." + Guidance);
    }
}
