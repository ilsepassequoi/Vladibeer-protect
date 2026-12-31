namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict anti-placebo sur le parking des cœurs CPU (déparquage forcé).</summary>
public enum CoreParkingVerdict
{
    /// <summary>Parking au défaut : Windows gère seul, à laisser.</summary>
    DefaultManagedByWindows,
    /// <summary>Parking désactivé globalement, sur secteur : placebo quasi sans conséquence.</summary>
    DisabledPlaceboOnAc,
    /// <summary>Parking désactivé globalement, sur batterie : gaspille l'autonomie, revenir au défaut.</summary>
    DisabledReconsiderOnBattery
}

/// <summary>Bilan du parking des cœurs + conseil guidé.</summary>
public sealed record CoreParkingAdvice(
    CoreParkingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur le PARKING DES CŒURS CPU — le fait de forcer tous les
/// cœurs « dégarés » en permanence (réglage d'alimentation processeur <c>CPMINCORES</c>, popularisé par des
/// outils tiers ou des guides « optimiseurs ») — d'après l'état global du parking et la source
/// d'alimentation (spec fiche 40/compl. — CPU + règle de vérité fiche 00). Le mythe visé : « désactiver le
/// parking des cœurs pour gagner des FPS ».
///
/// <para>Position honnête, DISTINCTE de <c>PowerPlanAdvisor</c> (qui juge le SCHÉMA d'alimentation) : ici il
/// s'agit spécifiquement du réglage de parking des cœurs.
/// <list type="bullet">
/// <item>Le parking laisse Windows mettre des cœurs au repos pour économiser l'énergie ; sous charge, le
/// planificateur les « dégare » en quelques millisecondes. Sur un Windows et un CPU modernes, cela ne cause
/// pas de saccades notables en jeu.</item>
/// <item>Forcer tous les cœurs dégarés est un placebo pour le jeu : aucun gain fiable, et un peu plus de
/// consommation et de chaleur au repos (nettement pénalisant sur batterie).</item>
/// <item>Les schémas « Performances élevées/ultimes » désactivent déjà le parking : le bricoler à la main est
/// alors redondant.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; on ne pousse jamais à désactiver le parking
/// « pour la perf ». Le changement n'est suggéré que sur batterie (coût d'autonomie réel) ; sur secteur, le
/// placebo étant quasi sans conséquence, revenir au défaut est seulement « raisonnable, sans enjeu ».
/// Réglage d'alimentation processeur (powercfg/registre, administrateur) ; l'application ne le modifie pas,
/// elle oriente, de façon réversible.</para>
/// </summary>
public static class CoreParkingAdvisor
{
    private const string Guidance =
        " Réglage d'alimentation du processeur (powercfg / registre, administrateur) ; l'application ne le " +
        "modifie pas, elle oriente. Aucune promesse de FPS.";

    public static CoreParkingAdvice Advise(bool coreParkingDisabledGlobally, bool onBattery)
    {
        if (!coreParkingDisabledGlobally)
        {
            return new CoreParkingAdvice(CoreParkingVerdict.DefaultManagedByWindows, false,
                "Le parking des cœurs est à son réglage par défaut : Windows gère seul et « dégare » les cœurs " +
                "en quelques millisecondes sous charge. Forcer tous les cœurs dégarés est un placebo pour le jeu " +
                "(aucun gain fiable) et augmente la consommation au repos ; rien à changer." + Guidance);
        }

        if (onBattery)
        {
            return new CoreParkingAdvice(CoreParkingVerdict.DisabledReconsiderOnBattery, true,
                "Le parking des cœurs est désactivé globalement, et vous êtes sur batterie : cela gaspille de " +
                "l'autonomie sans aucun bénéfice en jeu (le planificateur dégare déjà les cœurs sous charge en " +
                "quelques millisecondes). Revenez au réglage par défaut." + Guidance);
        }

        return new CoreParkingAdvice(CoreParkingVerdict.DisabledPlaceboOnAc, false,
            "Le parking des cœurs est désactivé globalement. Sur secteur, c'est un placebo quasi sans " +
            "conséquence : aucun gain de FPS, seulement un peu plus de consommation et de chaleur au repos. " +
            "Revenir au défaut est raisonnable, mais sans enjeu (les schémas « Performances élevées » le " +
            "désactivent déjà)." + Guidance);
    }
}
