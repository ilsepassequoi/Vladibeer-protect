namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'état minimal du processeur du plan d'alimentation.</summary>
public enum MinimumProcessorStateVerdict
{
    /// <summary>Valeur hors plage (&lt; 0 ou &gt; 100) : impossible à juger.</summary>
    Unknown,
    /// <summary>Valeur basse (défaut) : le processeur monte et redescend normalement.</summary>
    DefaultLowOptimal,
    /// <summary>Élevée sans être à 100 % : envisager de revenir au défaut bas.</summary>
    ElevatedConsiderLowering,
    /// <summary>Épinglée à 100 % : tweak « gaming » mythique, revenir au défaut bas.</summary>
    Pinned100Reconsider
}

/// <summary>Bilan de l'état minimal du processeur + conseil guidé.</summary>
public sealed record MinimumProcessorStateAdvice(
    MinimumProcessorStateVerdict Verdict,
    int MinimumPercent,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, en anti-placebo, sur l'« état minimal du processeur » du plan d'alimentation Windows
/// (Options d'alimentation → Gestion de l'alimentation du processeur), d'après le pourcentage réglé (spec
/// fiche 36 — plan d'alimentation + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>La valeur basse par défaut (de l'ordre de 5 %) laisse le processeur redescendre au repos ET monter
/// pleinement en charge : c'est le bon réglage pour la quasi-totalité des usages.</item>
/// <item>Le mettre à 100 % est un tweak « gaming » répandu mais trompeur : il épingle les fréquences en haut,
/// augmente la température, la consommation et le bruit au repos, et peut RÉDUIRE la marge de turbo (moins de
/// budget thermique/électrique) ; les processeurs modernes montent en quelques millisecondes sous charge, donc
/// il n'y a pas de gain réel en jeu.</item>
/// <item>Une valeur intermédiaire élevée n'a de sens que dans des cas de niche délibérés (certaines chaînes
/// audio pro sensibles à la latence), et reste un compromis.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de laisser le processeur gérer ses
/// fréquences (température, consommation, turbo), pas d'un levier de cadence. Le changement n'est suggéré que
/// si la valeur est élevée ou à 100 %. Distinct de <see cref="PowerPlanAdvisor"/> (choix du plan) et de
/// <see cref="CoreParkingAdvisor"/> (parcage des cœurs). Réglage guidé et réversible ; l'application ne
/// modifie rien.</para>
/// </summary>
public static class MinimumProcessorStateAdvisor
{
    /// <summary>À ce pourcentage ou en dessous, l'état minimal est considéré comme le défaut bas.</summary>
    public const int DefaultLowMaxPercent = 20;

    private const string Guidance =
        " Réglage guidé et réversible (Options d'alimentation → Gestion de l'alimentation du processeur → État " +
        "minimal du processeur) ; l'application ne modifie rien. Il s'agit de la gestion des fréquences " +
        "(température, consommation, turbo), pas de la cadence de rendu : aucune promesse de FPS.";

    public static MinimumProcessorStateAdvice Advise(int minimumProcessorStatePercent)
    {
        int pct = minimumProcessorStatePercent;

        if (pct < 0 || pct > 100)
        {
            return new MinimumProcessorStateAdvice(MinimumProcessorStateVerdict.Unknown, pct, false,
                "Valeur d'état minimal du processeur hors plage (0–100 %) : impossible à juger." + Guidance);
        }

        if (pct == 100)
        {
            return new MinimumProcessorStateAdvice(MinimumProcessorStateVerdict.Pinned100Reconsider, pct, true,
                "État minimal du processeur réglé à 100 % : c'est un tweak « gaming » répandu mais trompeur — il " +
                "épingle les fréquences en haut, augmente température, consommation et bruit au repos, et peut " +
                "réduire la marge de turbo, sans gain réel en jeu (le processeur monte déjà en quelques " +
                "millisecondes sous charge). Revenez au défaut bas (de l'ordre de 5 %)." + Guidance);
        }

        if (pct > DefaultLowMaxPercent)
        {
            return new MinimumProcessorStateAdvice(MinimumProcessorStateVerdict.ElevatedConsiderLowering, pct, true,
                $"État minimal du processeur élevé ({pct} %) sans être à 100 % : plus haut que le défaut sans " +
                "bénéfice clair en jeu. Envisagez de revenir au défaut bas (de l'ordre de 5 %), sauf si vous " +
                "l'avez relevé délibérément pour un cas précis (ex. audio pro sensible à la latence)." + Guidance);
        }

        return new MinimumProcessorStateAdvice(MinimumProcessorStateVerdict.DefaultLowOptimal, pct, false,
            $"État minimal du processeur bas ({pct} %), proche du défaut : le processeur redescend au repos et " +
            "monte pleinement en charge. Rien à changer." + Guidance);
    }
}
