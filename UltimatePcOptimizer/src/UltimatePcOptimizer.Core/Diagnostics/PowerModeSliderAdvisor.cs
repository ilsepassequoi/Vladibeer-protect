namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Position du curseur « Mode d'alimentation » de Windows 10/11.</summary>
public enum WindowsPowerMode
{
    /// <summary>Meilleure efficacité énergétique (bride un peu pour l'autonomie).</summary>
    BestPowerEfficiency,
    /// <summary>Équilibré (défaut).</summary>
    Balanced,
    /// <summary>Performances optimales (lève des brides d'économie d'énergie).</summary>
    BestPerformance
}

/// <summary>Verdict sur le curseur de mode d'alimentation.</summary>
public enum PowerModeSliderVerdict
{
    /// <summary>Curseur absent (plan Performances élevées/personnalisé) : rien à régler ici.</summary>
    SliderNotAvailableNothingHere,
    /// <summary>Sur secteur, Performances optimales : bon choix (gain surtout sur portable).</summary>
    AcBestPerformanceFine,
    /// <summary>Sur secteur, pas au maximum : passer à Performances optimales (surtout portable).</summary>
    AcConsiderBestPerformance,
    /// <summary>Sur batterie, Performances optimales : vide l'accu, redescendre conseillé.</summary>
    BatteryBestPerformanceDrains,
    /// <summary>Sur batterie, efficacité/équilibré : choix sensé pour l'autonomie.</summary>
    BatteryEfficiencyAppropriate
}

/// <summary>Bilan du curseur de mode d'alimentation + conseil guidé.</summary>
public sealed record PowerModeSliderAdvice(
    PowerModeSliderVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur le CURSEUR « Mode d'alimentation » de Windows 10/11
/// (Paramètres &gt; Système &gt; Alimentation : Meilleure efficacité énergétique / Équilibré / Performances
/// optimales) — un biais de POLITIQUE ÉNERGÉTIQUE superposé au plan Équilibré — d'après sa disponibilité, sa
/// position, la source d'alimentation et le type de machine (spec fiche 36 — alimentation + règle de vérité
/// fiche 00).
///
/// <para>DISTINCT du PLAN d'alimentation hérité (<see cref="PowerPlanAdvisor"/>, Panneau de configuration) :
/// le curseur n'apparaît que sur le plan Équilibré et agit par-dessus lui ; un plan Performances
/// élevées/Ultimes ou personnalisé le fait disparaître. Complète <see cref="PowerSourceAdvisor"/>
/// (secteur vs batterie).</para>
///
/// <para>Position honnête : « Performances optimales » lève surtout des brides d'économie d'énergie au repos.
/// Sur un PORTABLE sur secteur, cela peut aider à TENIR les fréquences sous charge (moins de throttling) ;
/// sur un POSTE FIXE l'effet est généralement négligeable (le CPU/GPU montent déjà en charge). Sur BATTERIE,
/// « Performances optimales » vide l'accu vite et peut quand même throttler : l'efficacité/l'équilibré est le
/// choix sensé, sauf à se brancher.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un biais de politique énergétique, pas
/// un levier de cadence. Réglage guidé (Paramètres &gt; Système &gt; Alimentation) et réversible ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class PowerModeSliderAdvisor
{
    private const string Guidance =
        " Réglage guidé (Paramètres > Système > Alimentation) et réversible ; l'application ne modifie rien. " +
        "C'est un biais de politique énergétique, pas un levier de cadence : aucune promesse de FPS.";

    public static PowerModeSliderAdvice Advise(bool sliderAvailable, WindowsPowerMode setting, bool onAcPower, bool isLaptop)
    {
        if (!sliderAvailable)
        {
            return new PowerModeSliderAdvice(PowerModeSliderVerdict.SliderNotAvailableNothingHere, false,
                "Le curseur de mode d'alimentation est absent : vous êtes sur un plan Performances " +
                "élevées/Ultimes ou personnalisé, qui gouverne déjà la politique d'énergie. Rien à régler ici " +
                "(voir plutôt le plan d'alimentation)." + Guidance);
        }

        string machineNote = isLaptop
            ? " Sur un portable, cela aide à tenir les fréquences sous charge (moins de throttling)."
            : " Sur un poste fixe, l'effet est généralement négligeable (le matériel monte déjà en charge).";

        if (onAcPower)
        {
            if (setting == WindowsPowerMode.BestPerformance)
            {
                return new PowerModeSliderAdvice(PowerModeSliderVerdict.AcBestPerformanceFine, false,
                    "Sur secteur avec « Performances optimales » : bon choix, rien à changer." + machineNote +
                    " Ce n'est pas un gain de FPS, seulement moins d'économies d'énergie au repos." + Guidance);
            }

            return new PowerModeSliderAdvice(PowerModeSliderVerdict.AcConsiderBestPerformance, true,
                "Sur secteur sans être sur « Performances optimales » : vous pouvez l'y mettre pour le jeu." +
                machineNote + " À prendre comme un réglage optionnel et réversible, pas comme un gain de FPS." +
                Guidance);
        }

        // Sur batterie
        if (setting == WindowsPowerMode.BestPerformance)
        {
            return new PowerModeSliderAdvice(PowerModeSliderVerdict.BatteryBestPerformanceDrains, true,
                "Sur batterie avec « Performances optimales » : cela vide l'accu rapidement et peut quand même " +
                "throttler. Redescendez sur Équilibré ou Meilleure efficacité, sauf à vous brancher pour une " +
                "session exigeante." + Guidance);
        }

        return new PowerModeSliderAdvice(PowerModeSliderVerdict.BatteryEfficiencyAppropriate, false,
            "Sur batterie avec un mode efficacité/équilibré : c'est le choix sensé pour l'autonomie. Branchez-" +
            "vous pour les jeux exigeants si vous voulez lever les brides." + Guidance);
    }
}
