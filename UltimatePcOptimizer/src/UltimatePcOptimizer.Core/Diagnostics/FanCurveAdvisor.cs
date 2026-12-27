namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la courbe de ventilation (vitesse des ventilateurs selon la température).</summary>
public enum FanCurveVerdict
{
    /// <summary>Ni throttling ni bruit excessif : courbe équilibrée, rien à changer.</summary>
    BalancedNoChange,
    /// <summary>Throttling, ventilateurs pas déjà saturés : courbe plus agressive (au prix du bruit).</summary>
    ThrottlingRaiseCurve,
    /// <summary>Throttling malgré des ventilateurs déjà bruyants : le goulot est ailleurs.</summary>
    ThrottlingDespiteLoudFans,
    /// <summary>Ventilateurs bruyants sans chaleur : adoucir la courbe (marge thermique disponible).</summary>
    LoudWithoutHeatEaseCurve
}

/// <summary>Bilan de la courbe de ventilation + conseil guidé.</summary>
public sealed record FanCurveAdvice(
    FanCurveVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur la COURBE DE VENTILATION (correspondance température →
/// vitesse des ventilateurs), d'après l'observation d'un throttling THERMIQUE et d'un bruit de ventilateurs
/// excessif au regard de la chaleur réelle (spec section CPU/GPU/refroidissement + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Une courbe plus AGRESSIVE (ventilateurs qui montent plus tôt/plus fort) baisse les températures et
/// peut réduire le throttling, SOUTENant les fréquences — mais au prix du BRUIT.</item>
/// <item>Une courbe silencieuse garde le calme mais risque des températures plus hautes et du throttling.</item>
/// <item>C'est un vrai ARBITRAGE refroidissement/bruit, pas un gain gratuit : sur une machine qui n'est PAS
/// limitée thermiquement, une courbe plus agressive n'ajoute que du bruit sans bénéfice.</item>
/// <item>Si le throttling persiste alors que les ventilateurs sont DÉJÀ au maximum, le goulot n'est plus la
/// courbe (flux d'air, poussière, pâte thermique, température ambiante, ou undervolting).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — arbitrage refroidissement/bruit ; cela n'aide
/// la performance que si la machine est limitée thermiquement. L'application ne contrôle JAMAIS les
/// ventilateurs (cohérent avec <see cref="ThermalHeadroomAssessor"/>) : elle guide (BIOS ou utilitaire du
/// fabricant). Distinct de <see cref="UndervoltAdvisor"/> (baisser la tension) ; réglage réversible ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class FanCurveAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (courbe de ventilation dans le BIOS ou l'utilitaire du fabricant) ; " +
        "l'application ne contrôle pas les ventilateurs, elle guide. Arbitrage refroidissement/bruit : aide la " +
        "performance seulement si la machine est limitée thermiquement, aucune promesse de FPS.";

    public static FanCurveAdvice Advise(bool thermalThrottlingObserved, bool fansNeedlesslyLoud)
    {
        if (thermalThrottlingObserved)
        {
            if (fansNeedlesslyLoud)
            {
                return new FanCurveAdvice(FanCurveVerdict.ThrottlingDespiteLoudFans, true,
                    "Throttling thermique alors que les ventilateurs sont DÉJÀ bruyants/agressifs : la courbe " +
                    "n'est plus le goulot d'étranglement. Cherchez ailleurs — flux d'air et poussière du " +
                    "boîtier, pâte thermique, température ambiante, ou undervolting ; le système de " +
                    "refroidissement est à sa limite." + Guidance);
            }

            return new FanCurveAdvice(FanCurveVerdict.ThrottlingRaiseCurve, true,
                "Throttling thermique et ventilateurs pas encore au maximum : une courbe de ventilation plus " +
                "agressive (montée plus tôt/plus forte) peut baisser les températures et réduire le throttling, " +
                "au prix d'un peu de bruit. Vérifiez aussi le flux d'air et la poussière." + Guidance);
        }

        if (fansNeedlesslyLoud)
        {
            return new FanCurveAdvice(FanCurveVerdict.LoudWithoutHeatEaseCurve, true,
                "Ventilateurs bruyants sans chaleur problématique : vous avez de la marge thermique, adoucissez " +
                "la courbe pour gagner en silence — aucun coût de performance puisqu'il n'y a pas de throttling." +
                Guidance);
        }

        return new FanCurveAdvice(FanCurveVerdict.BalancedNoChange, false,
            "Ni throttling thermique ni bruit excessif : la courbe de ventilation est bien équilibrée, rien à " +
            "changer. Une courbe plus agressive n'ajouterait que du bruit sans bénéfice de performance." +
            Guidance);
    }
}
