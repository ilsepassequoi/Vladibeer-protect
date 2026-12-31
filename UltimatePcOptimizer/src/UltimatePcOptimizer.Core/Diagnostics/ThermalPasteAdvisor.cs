namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur un éventuel changement de pâte thermique (TIM).</summary>
public enum ThermalPasteVerdict
{
    /// <summary>Pas de throttling thermique : un changement de pâte n'est pas nécessaire.</summary>
    NoThrottlingNotNeeded,
    /// <summary>Throttling mais machine récente : la pâte n'est quasi jamais en cause, chercher ailleurs.</summary>
    ThrottlingButRecentLookElsewhere,
    /// <summary>Throttling sur machine ancienne, causes moins chères pas écartées : les vérifier d'abord.</summary>
    RuleOutCheaperCausesFirst,
    /// <summary>Throttling, machine ancienne, causes moins chères écartées : changer la pâte est raisonnable.</summary>
    RepasteLikelyToHelp
}

/// <summary>Bilan d'un changement de pâte thermique + conseil guidé.</summary>
public sealed record ThermalPasteAdvice(
    ThermalPasteVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME et l'ÂGE, sur un éventuel changement de PÂTE THERMIQUE (TIM — le
/// matériau qui transfère la chaleur de la puce au refroidisseur), d'après un throttling thermique observé,
/// l'ancienneté de la machine et le fait que les causes moins chères aient déjà été écartées (spec fiche 50 —
/// refroidissement + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>La pâte se dégrade sur des ANNÉES (elle sèche, « pump-out »), ce qui fait monter les températures.
/// Mais la changer n'aide QUE si la pâte usée est réellement la cause — soit une machine ANCIENNE dont les
/// températures montent APRÈS avoir écarté poussière, flux d'air et courbe de ventilation.</item>
/// <item>Sur une machine NEUVE ou récente, la pâte va bien : la changer n'apporte rien et comporte un RISQUE
/// si c'est mal fait (démontage).</item>
/// <item>C'est une opération de MAINTENANCE qui RESTAURE un refroidissement perdu — ce n'est pas un « mod » de
/// performance et cela ne dépasse pas l'origine.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. Piloté par symptôme + âge ; écarter d'abord les
/// causes moins chères (sans démontage). Réversible (ré-application) mais demande un démontage soigneux ;
/// l'application ne fait rien et guide. Distinct de <see cref="FanCurveAdvisor"/> (vitesse des ventilateurs) et
/// de <see cref="ThermalHeadroomAssessor"/> (mesure de la marge thermique).</para>
/// </summary>
public static class ThermalPasteAdvisor
{
    private const string Guidance =
        " Opération de maintenance réversible (ré-application) mais qui demande un démontage soigneux ; " +
        "l'application ne fait rien et guide. Elle restaure un refroidissement perdu, ce n'est pas un gain " +
        "au-delà de l'origine : aucune promesse de FPS.";

    public static ThermalPasteAdvice Advise(
        bool thermalThrottlingObserved, bool systemSeveralYearsOld, bool cheaperCausesRuledOut)
    {
        if (!thermalThrottlingObserved)
        {
            return new ThermalPasteAdvice(ThermalPasteVerdict.NoThrottlingNotNeeded, false,
                "Pas de throttling thermique : changer la pâte n'est pas nécessaire. La pâte restaure un " +
                "refroidissement perdu, ce n'est pas un gain de performance sur une machine qui ne chauffe " +
                "pas." + Guidance);
        }

        if (!systemSeveralYearsOld)
        {
            return new ThermalPasteAdvice(ThermalPasteVerdict.ThrottlingButRecentLookElsewhere, false,
                "Throttling thermique, mais la machine est récente : la pâte n'est quasiment jamais en cause " +
                "sur un système récent. Cherchez ailleurs — pression/contact du refroidisseur, poussière, flux " +
                "d'air, courbe de ventilation, température ambiante." + Guidance);
        }

        if (!cheaperCausesRuledOut)
        {
            return new ThermalPasteAdvice(ThermalPasteVerdict.RuleOutCheaperCausesFirst, false,
                "Throttling sur une machine ancienne : avant de changer la pâte, écartez d'abord les causes " +
                "moins chères et sans démontage — poussière, flux d'air, courbe de ventilation, température " +
                "ambiante. Ne démontez que si elles sont écartées." + Guidance);
        }

        return new ThermalPasteAdvice(ThermalPasteVerdict.RepasteLikelyToHelp, true,
            "Throttling sur une machine ancienne, causes moins chères écartées : changer la pâte est une étape " +
            "raisonnable — une pâte séchée / « pump-out » est une vraie cause après des années. Appliquez " +
            "proprement, vérifiez le contact, et retestez les températures." + Guidance);
    }
}
