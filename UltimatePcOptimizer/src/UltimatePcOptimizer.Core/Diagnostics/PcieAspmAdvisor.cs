namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Réglage « Gestion de l'alimentation de l'état de liaison PCI Express » (ASPM) du plan d'alimentation.</summary>
public enum AspmSetting
{
    /// <summary>Désactivé : liaison maintenue à pleine puissance.</summary>
    Off,
    /// <summary>Économies modérées.</summary>
    Moderate,
    /// <summary>Économies maximales.</summary>
    Maximum
}

/// <summary>Verdict sur l'ASPM PCI Express.</summary>
public enum PcieAspmVerdict
{
    /// <summary>Désactivé sur secteur : liaison réactive, bon choix.</summary>
    OffOnAcOptimal,
    /// <summary>Économies actives sur secteur : désactivation possible (micro-latence).</summary>
    SavingsOnAcConsiderOff,
    /// <summary>Économies actives sur batterie : garder (autonomie).</summary>
    SavingsOnBatteryKeep,
    /// <summary>Désactivé sur batterie : vide plus vite, à reconsidérer.</summary>
    OffOnBatteryReconsider
}

/// <summary>Bilan de l'ASPM PCI Express + conseil guidé.</summary>
public sealed record PcieAspmAdvice(
    PcieAspmVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la « Gestion de l'alimentation de l'état de liaison PCI Express » (ASPM) du plan
/// d'alimentation Windows — Désactivé / Économies modérées / Économies maximales — d'après le réglage courant et
/// la source d'alimentation (spec fiche 36 — plan d'alimentation + règle de vérité fiche 00). L'ASPM laisse la liaison
/// PCIe descendre en état basse consommation au repos : cela économise de l'énergie mais peut ajouter une
/// MICRO-latence au réveil de la liaison (GPU/SSD).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Désactivé (« Off »), la liaison reste à pleine puissance : pas de latence de réveil, au prix d'un peu
/// plus de consommation. Sur un poste de bureau branché, c'est un réglage à faible risque.</item>
/// <item>L'écart de latence réel est généralement TRÈS FAIBLE : ce n'est pas un levier magique, juste un
/// compromis micro-latence / consommation.</item>
/// <item>Sur batterie, l'ASPM économise une énergie non négligeable : gardez les économies tant que vous n'êtes
/// pas branché.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est un compromis micro-latence de
/// liaison vs consommation, pas la cadence. Le changement n'est suggéré que pour désactiver l'ASPM SUR SECTEUR
/// (coût en énergie négligeable branché). Distinct de <see cref="PowerPlanAdvisor"/> (plan global),
/// <see cref="PowerThrottlingAdvisor"/>, <see cref="UsbSelectiveSuspendAdvisor"/> et de
/// <see cref="PcieLinkAdvisor"/> (largeur/génération du lien). Réglage guidé (options avancées du plan
/// d'alimentation) ; l'application ne modifie rien.</para>
/// </summary>
public static class PcieAspmAdvisor
{
    private const string Guidance =
        " Réglage guidé (options avancées du plan d'alimentation), réversible ; l'application ne modifie rien. " +
        "Le sujet est un compromis micro-latence / consommation, pas la cadence : aucune promesse de FPS.";

    public static PcieAspmAdvice Advise(AspmSetting setting, bool onAcPower)
    {
        if (onAcPower)
        {
            if (setting == AspmSetting.Off)
            {
                return new PcieAspmAdvice(PcieAspmVerdict.OffOnAcOptimal, false,
                    "ASPM désactivé sur secteur : la liaison PCIe reste à pleine puissance, sans micro-latence " +
                    "de réveil. Bon choix branché. Rien a changer." + Guidance);
            }

            return new PcieAspmAdvice(PcieAspmVerdict.SavingsOnAcConsiderOff, true,
                "Économies d'énergie ASPM actives sur secteur : vous pouvez les désactiver pour garder la " +
                "liaison PCIe pleinement réactive (évite une micro-latence au réveil du GPU/SSD) ; branché, le " +
                "surcoût en énergie est négligeable. À noter : l'écart réel est généralement très faible, ce " +
                "n'est pas un levier magique." + Guidance);
        }

        // Sur batterie
        if (setting == AspmSetting.Off)
        {
            return new PcieAspmAdvice(PcieAspmVerdict.OffOnBatteryReconsider, false,
                "ASPM désactivé sur batterie : la liaison reste à pleine puissance et vide l'accu plus vite. Si " +
                "vous visez l'autonomie, autorisez les économies d'énergie (la micro-latence est un compromis " +
                "acceptable débranché)." + Guidance);
        }

        return new PcieAspmAdvice(PcieAspmVerdict.SavingsOnBatteryKeep, false,
            "Économies d'énergie ASPM actives sur batterie : c'est le bon choix, elles économisent une énergie " +
            "non négligeable. Gardez-les tant que vous n'êtes pas branché." + Guidance);
    }
}
