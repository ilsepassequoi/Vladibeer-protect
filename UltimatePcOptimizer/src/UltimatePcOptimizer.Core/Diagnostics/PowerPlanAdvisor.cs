using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Plan d'alimentation Windows actif.</summary>
public enum PowerPlanKind
{
    /// <summary>Économie d'énergie (bride les fréquences).</summary>
    PowerSaver,
    /// <summary>Équilibré (défaut ; monte les fréquences sous charge).</summary>
    Balanced,
    /// <summary>Performances élevées.</summary>
    HighPerformance,
    /// <summary>Performances ultimes.</summary>
    Ultimate,
    /// <summary>Plan inconnu / non reconnu.</summary>
    Unknown
}

/// <summary>Verdict d'adéquation du plan d'alimentation au contexte.</summary>
public enum PowerPlanVerdict
{
    /// <summary>Choix idéal pour le contexte.</summary>
    Ideal,
    /// <summary>Convenable (sans être le meilleur choix).</summary>
    Acceptable,
    /// <summary>Trop bridé pour le contexte (fréquences limitées).</summary>
    SuboptimalLow,
    /// <summary>Trop gourmand pour le contexte (conso/chaleur/autonomie).</summary>
    SuboptimalHigh,
    /// <summary>Plan inconnu : pas de conseil.</summary>
    Unknown
}

/// <summary>Bilan du plan d'alimentation + conseil guidé.</summary>
public sealed record PowerPlanAssessment(
    PowerPlanVerdict Verdict,
    PowerPlanKind Plan,
    string Guidance);

/// <summary>
/// Conseille PUREMENT sur le PLAN D'ALIMENTATION actif face au scénario et à la source (secteur/batterie)
/// — spec fiche 36. Complète <see cref="PowerSourceAdvisor"/> (secteur vs batterie) : ici on juge le SCHÉMA
/// choisi. L'exécuteur de plan (réversible) existe déjà ; ce conseiller ne fait que recommander.
///
/// <para><b>Honnêteté (fiche 00) :</b> le plan agit sur la STABILITÉ des fréquences / la latence /
/// l'autonomie / la chaleur, pas sur un nombre de FPS — aucune promesse chiffrée. « Équilibré » est le bon
/// défaut (Windows monte les fréquences sous charge) ; « Performances élevées » n'aide en compétition que
/// sur SECTEUR (sur batterie il vide l'accu et peut déclencher un throttling qui annule le bénéfice) ;
/// « Performances ultimes » n'apporte qu'un gain marginal ; « Économie d'énergie » bride les fréquences.
/// Le mixte est rangé avec le compétitif. Plan inconnu → inconnu.</para>
/// </summary>
public static class PowerPlanAdvisor
{
    public static PowerPlanAssessment Assess(PowerPlanKind plan, UsageScenario scenario, bool onBattery)
    {
        if (plan == PowerPlanKind.Unknown)
            return new PowerPlanAssessment(PowerPlanVerdict.Unknown, plan,
                "Plan d'alimentation inconnu : impossible de conseiller.");

        var fastPaced = scenario is UsageScenario.Competitive or UsageScenario.Mixed;
        var (verdict, guidance) = plan switch
        {
            PowerPlanKind.Balanced => (PowerPlanVerdict.Ideal, fastPaced
                ? "Plan « Équilibré » : bon choix par défaut — sous charge, Windows monte les fréquences au " +
                  "maximum. En compétition, « Performances élevées » est une option pour réduire la variation " +
                  "de fréquence (core parking), sans promesse de FPS."
                : "Plan « Équilibré » : choix idéal pour l'usage général et le streaming — fréquences montées " +
                  "sous charge, conso et chaleur maîtrisées."),

            PowerPlanKind.HighPerformance when onBattery => (PowerPlanVerdict.SuboptimalHigh,
                "Plan « Performances élevées » sur batterie : autonomie fortement réduite, et sur portable la " +
                "chaleur soutenue peut déclencher un throttling qui annule le bénéfice. Repasser en « Équilibré » " +
                "sur batterie."),
            PowerPlanKind.HighPerformance when fastPaced => (PowerPlanVerdict.Ideal,
                "Plan « Performances élevées » sur secteur en compétition : fréquences stables, pas de core " +
                "parking → latence plus régulière. Coût assumé : conso et chaleur. Aucune promesse de FPS."),
            PowerPlanKind.HighPerformance => (PowerPlanVerdict.Acceptable,
                "Plan « Performances élevées » : un peu plus de conso et de chaleur pour un gain limité en usage " +
                "général/streaming ; « Équilibré » suffit le plus souvent."),

            PowerPlanKind.Ultimate when onBattery => (PowerPlanVerdict.SuboptimalHigh,
                "Plan « Performances ultimes » sur batterie : autonomie très réduite et risque de throttling sur " +
                "portable. Repasser en « Équilibré » sur batterie."),
            PowerPlanKind.Ultimate => (PowerPlanVerdict.Acceptable,
                "Plan « Performances ultimes » : gain marginal sur « Performances élevées » pour plus de conso et " +
                "de chaleur ; souvent inutile. « Équilibré » ou « Performances élevées » suffisent."),

            PowerPlanKind.PowerSaver when onBattery => (PowerPlanVerdict.Acceptable,
                "Plan « Économie d'énergie » sur batterie : choix cohérent pour l'autonomie ; il bride les " +
                "fréquences, donc performances en retrait — compromis assumé. Sur secteur, repasser en « Équilibré »."),
            PowerPlanKind.PowerSaver => (PowerPlanVerdict.SuboptimalLow,
                "Plan « Économie d'énergie » sur secteur : il bride les fréquences inutilement (latence irrégulière, " +
                "à-coups). Repasser en « Équilibré ». Aucune promesse de FPS, mais la régularité y gagne."),

            _ => (PowerPlanVerdict.Unknown, "Plan d'alimentation inconnu : impossible de conseiller.")
        };

        return new PowerPlanAssessment(verdict, plan, guidance);
    }
}
