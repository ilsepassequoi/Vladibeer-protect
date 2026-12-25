namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict anti-placebo sur la limitation de puissance Windows (Power Throttling / EcoQoS).</summary>
public enum PowerThrottlingVerdict
{
    /// <summary>Par défaut (active) : à laisser — le premier plan n'est pas bridé, elle économise sur l'arrière-plan.</summary>
    DefaultLeaveEnabled,
    /// <summary>Désactivée globalement, sur batterie : à réactiver (aucun gain en jeu, autonomie réduite).</summary>
    GloballyDisabledReconsiderOnBattery,
    /// <summary>Désactivée globalement, sur secteur : placebo à réactiver (aucun gain en jeu, conso/chaleur de fond en plus).</summary>
    GloballyDisabledPlaceboReconsider
}

/// <summary>Bilan de la limitation de puissance + conseil guidé.</summary>
public sealed record PowerThrottlingAdvice(
    PowerThrottlingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur la limitation de puissance de Windows (Power Throttling /
/// EcoQoS) — spec fiche alimentation 36/compl. + règle de vérité fiche 00. Windows réduit la fréquence des
/// processus en ARRIÈRE-PLAN / invisibles pour économiser l'énergie ; une application au PREMIER PLAN (votre
/// jeu) n'est PAS bridée par ce mécanisme. « Désactiver le Power Throttling pour gagner des FPS » est un
/// réglage placebo répandu.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>La laisser active est le bon défaut : votre jeu au premier plan n'est de toute façon pas bridé, et
/// elle évite que les tâches de fond consomment inutilement.</item>
/// <item>La désactiver globalement n'apporte aucun gain au jeu (le premier plan n'était pas concerné) et
/// augmente la consommation et la chaleur sur les processus de fond.</item>
/// <item>Sur batterie, la désactiver réduit nettement l'autonomie, toujours sans bénéfice en jeu.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; on ne pousse jamais à la désactiver « pour la
/// perf » ; quand elle est désactivée, le conseil va dans le sens par défaut (la réactiver). Le réglage est
/// une stratégie d'alimentation (registre/`powercfg`, administrateur) ; l'application ne le modifie pas, elle
/// oriente de façon guidée et réversible. Entrées booléennes toujours valides : pas d'état « inconnu ».
/// Distinct de <see cref="PowerPlanAdvisor"/> (schéma d'alimentation) et du throttling THERMIQUE (chaleur).</para>
/// </summary>
public static class PowerThrottlingAdvisor
{
    private const string Guidance =
        " Réglage guidé : il s'agit d'une stratégie d'alimentation (via powercfg / registre, droits " +
        "administrateur) ; l'application ne la modifie pas. Aucune promesse de FPS.";

    public static PowerThrottlingAdvice Advise(bool powerThrottlingGloballyDisabled, bool onBattery)
    {
        if (!powerThrottlingGloballyDisabled)
        {
            return new PowerThrottlingAdvice(PowerThrottlingVerdict.DefaultLeaveEnabled, false,
                "La limitation de puissance (Power Throttling / EcoQoS) est active : c'est le bon défaut. Elle ne " +
                "ralentit QUE les processus en arrière-plan ou invisibles ; votre jeu au premier plan n'est jamais " +
                "bridé par elle. La désactiver « pour le jeu » est un placebo, sans effet sur vos FPS." + Guidance);
        }

        if (onBattery)
        {
            return new PowerThrottlingAdvice(PowerThrottlingVerdict.GloballyDisabledReconsiderOnBattery, true,
                "La limitation de puissance est désactivée globalement et vous êtes sur batterie : cela n'aide pas " +
                "le jeu (le premier plan n'était de toute façon pas bridé) et réduit nettement l'autonomie. " +
                "Réactivez-la — c'est le sens par défaut." + Guidance);
        }

        return new PowerThrottlingAdvice(PowerThrottlingVerdict.GloballyDisabledPlaceboReconsider, true,
            "La limitation de puissance est désactivée globalement (sur secteur) : aucun bénéfice en jeu — le " +
            "premier plan n'était pas concerné — et seulement plus de consommation et de chaleur sur les tâches " +
            "de fond. Réactivez-la ; sa désactivation « pour la perf » est un placebo courant." + Guidance);
    }
}
