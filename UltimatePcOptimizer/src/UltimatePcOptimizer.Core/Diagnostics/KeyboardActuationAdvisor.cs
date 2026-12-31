namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le point d'actionnement / Rapid Trigger d'un clavier à effet Hall.</summary>
public enum KeyboardActuationVerdict
{
    /// <summary>Clavier non à effet Hall : actionnement fixe, pas de Rapid Trigger, rien à régler.</summary>
    NotHallEffectNothingToTune,
    /// <summary>Appuis accidentels dus à un actionnement trop bas : le remonter un peu.</summary>
    RaiseActuationPoint,
    /// <summary>Pas de problème d'appuis et Rapid Trigger éteint : option (autorisée) à essayer.</summary>
    ConsiderRapidTrigger,
    /// <summary>Pas d'appuis accidentels et Rapid Trigger actif : bien réglé.</summary>
    WellTunedFine
}

/// <summary>Bilan du point d'actionnement / Rapid Trigger + conseil guidé.</summary>
public sealed record KeyboardActuationAdvice(
    KeyboardActuationVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le POINT D'ACTIONNEMENT réglable et le RAPID TRIGGER des claviers à effet Hall /
/// magnétiques analogiques, d'après le type de clavier, la survenue d'appuis accidentels dus à un actionnement
/// trop bas et l'activation du Rapid Trigger (spec fiche 67 — périphériques + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Un point d'actionnement plus BAS (course plus courte) registre plus vite mais multiplie les appuis
/// ACCIDENTELS/fautes de frappe ; plus HAUT, l'inverse. « Le plus bas possible » n'est PAS automatiquement le
/// meilleur : c'est un arbitrage.</item>
/// <item>Le Rapid Trigger réinitialise la touche dès le relâchement (reset selon le mouvement, pas un point
/// fixe), ce qui facilite les appuis répétés rapides et un contre-strafe propre.</item>
/// <item>Contrairement à la résolution SOCD / « Snap Tap » (interdite dans CS2/Valorant), le Rapid Trigger est
/// GÉNÉRALEMENT AUTORISÉ — c'est un reset par touche, pas une annulation de touches opposées. En cas de doute
/// sur un titre précis, vérifier sa politique.</item>
/// <item>Ne concerne que les claviers à effet Hall/analogiques ; un clavier mécanique classique a un
/// actionnement fixe et pas de Rapid Trigger.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — ressenti/latence d'entrée, pas de cadence.
/// « Le plus bas » n'est pas « le mieux ». Distinct de <see cref="SnapTapSocdAdvisor"/> (SOCD/Snap Tap,
/// INTERDIT) et de <see cref="KeyboardRolloverAdvisor"/> (NKRO/anti-ghosting). Réglage guidé et réversible
/// (logiciel/firmware du clavier) ; l'application ne modifie rien.</para>
/// </summary>
public static class KeyboardActuationAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (logiciel/firmware du clavier) ; l'application ne modifie rien. Ressenti " +
        "d'entrée, pas de performance : aucune promesse de FPS.";

    public static KeyboardActuationAdvice Advise(
        bool hallEffectKeyboard, bool accidentalPressesFromLowActuation, bool rapidTriggerEnabled)
    {
        if (!hallEffectKeyboard)
        {
            return new KeyboardActuationAdvice(KeyboardActuationVerdict.NotHallEffectNothingToTune, false,
                "Clavier mécanique classique (non à effet Hall) : le point d'actionnement est fixe et il n'y a " +
                "pas de Rapid Trigger, rien à régler ici — n'en attendez pas ces fonctions." + Guidance);
        }

        if (accidentalPressesFromLowActuation)
        {
            return new KeyboardActuationAdvice(KeyboardActuationVerdict.RaiseActuationPoint, true,
                "Appuis accidentels / fautes de frappe dus à un point d'actionnement trop bas : remontez-le " +
                "légèrement. « Le plus bas possible » n'est pas automatiquement le meilleur — c'est un arbitrage " +
                "entre vitesse de registre et appuis non voulus." + Guidance);
        }

        if (!rapidTriggerEnabled)
        {
            return new KeyboardActuationAdvice(KeyboardActuationVerdict.ConsiderRapidTrigger, false,
                "Pas de problème d'appuis accidentels et Rapid Trigger éteint : le Rapid Trigger est une option " +
                "légitime (et GÉNÉRALEMENT AUTORISÉE, contrairement au SOCD / « Snap Tap ») pour des appuis " +
                "répétés plus rapides et un contre-strafe propre. Vous pouvez l'essayer ; en cas de doute sur un " +
                "titre, vérifiez sa politique." + Guidance);
        }

        return new KeyboardActuationAdvice(KeyboardActuationVerdict.WellTunedFine, false,
            "Pas d'appuis accidentels et Rapid Trigger actif : c'est bien réglé, rien à changer. Le Rapid " +
            "Trigger est généralement autorisé ; ne revérifiez une politique que si vous passez à un titre aux " +
            "règles inhabituelles." + Guidance);
    }
}
