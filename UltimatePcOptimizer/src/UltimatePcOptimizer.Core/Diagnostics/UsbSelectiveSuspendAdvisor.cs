namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la suspension sélective USB (réglage du plan d'alimentation, périphériques d'entrée).</summary>
public enum UsbSelectiveSuspendVerdict
{
    /// <summary>Déjà désactivée : adapté à un poste fixe branché (pas de latence de réveil USB).</summary>
    DisabledFineOnAcDesktop,
    /// <summary>Active sur batterie, aucun symptôme : la garder (économise l'autonomie).</summary>
    EnabledKeepOnBattery,
    /// <summary>Active avec symptômes de réveil/coupure : envisager de la désactiver (ciblé, réversible).</summary>
    EnabledSymptomsConsiderDisable,
    /// <summary>Active sur secteur sans symptôme : optionnel, petite assurance anti-latence de réveil.</summary>
    EnabledNoSymptomsOptional
}

/// <summary>Bilan de la suspension sélective USB + conseil guidé.</summary>
public sealed record UsbSelectiveSuspendAdvice(
    UsbSelectiveSuspendVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la SUSPENSION SÉLECTIVE USB du plan d'alimentation — le réglage global « Paramètres
/// USB → Suspension sélective USB » — pour les PÉRIPHÉRIQUES D'ENTRÉE (souris, clavier, manette), d'après son
/// état, la source d'alimentation et d'éventuels symptômes de réveil/coupure (spec fiche 36 — alimentation +
/// règle de vérité fiche 00).
///
/// <para>À NE PAS CONFONDRE avec <c>NetworkAdapterTuningAdvisor</c>, qui traite la propriété « Selective
/// Suspend » d'une CARTE RÉSEAU USB (gestion d'alimentation par périphérique) : ici il s'agit du réglage
/// GLOBAL du plan d'alimentation qui met en veille des périphériques USB inactifs.</para>
///
/// <para>Position honnête, pilotée par le SYMPTÔME :
/// <list type="bullet">
/// <item>Sur un poste fixe branché, désactiver la suspension sélective USB est un choix raisonnable : cela
/// évite une éventuelle latence de réveil d'un périphérique endormi, au prix d'un léger surcoût de
/// consommation au repos (négligeable sur secteur).</item>
/// <item>Sur batterie, la laisser active économise l'autonomie ; sans symptôme, on n'y touche pas.</item>
/// <item>On ne la désactive que si des coupures ou des latences de réveil de périphériques sont RÉELLEMENT
/// constatées — pas « par précaution ».</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — cela concerne la FIABILITÉ et la latence de
/// RÉVEIL des périphériques d'entrée, pas les images par seconde. Réglage du plan d'alimentation (powercfg),
/// réversible ; l'application ne le modifie pas, elle oriente. Le changement n'est suggéré que sur symptôme
/// constaté.</para>
/// </summary>
public static class UsbSelectiveSuspendAdvisor
{
    private const string Guidance =
        " Réglage du plan d'alimentation (Paramètres USB → Suspension sélective USB, powercfg), réversible ; " +
        "l'application ne le modifie pas, elle oriente. Aucune promesse de FPS.";

    public static UsbSelectiveSuspendAdvice Advise(
        bool usbSelectiveSuspendEnabled, bool onBattery, bool peripheralHiccupsReported)
    {
        if (!usbSelectiveSuspendEnabled)
        {
            string batteryNote = onBattery
                ? " Sur batterie, la réactiver économiserait un peu d'autonomie — à vous selon la priorité."
                : " Sur secteur, le surcoût de consommation au repos est négligeable.";
            return new UsbSelectiveSuspendAdvice(UsbSelectiveSuspendVerdict.DisabledFineOnAcDesktop, false,
                "La suspension sélective USB est déjà désactivée : adapté à un poste de jeu branché (pas de " +
                "latence de réveil d'un périphérique USB endormi)." + batteryNote + Guidance);
        }

        if (peripheralHiccupsReported)
        {
            string batteryTradeoff = onBattery
                ? " Sur batterie, la désactiver augmentera un peu la consommation : à arbitrer."
                : string.Empty;
            return new UsbSelectiveSuspendAdvice(UsbSelectiveSuspendVerdict.EnabledSymptomsConsiderDisable, true,
                "Des coupures ou des latences de réveil de périphériques d'entrée sont signalées : la suspension " +
                "sélective USB peut en être la cause. La désactiver peut résoudre le problème ; c'est ciblé et " +
                "réversible." + batteryTradeoff + Guidance);
        }

        if (onBattery)
        {
            return new UsbSelectiveSuspendAdvice(UsbSelectiveSuspendVerdict.EnabledKeepOnBattery, false,
                "Sur batterie et sans symptôme : laissez la suspension sélective USB active, elle économise " +
                "l'autonomie. Si des coupures de périphériques apparaissent manette/souris branchée, vous pourrez " +
                "la désactiver à ce moment-là." + Guidance);
        }

        return new UsbSelectiveSuspendAdvice(UsbSelectiveSuspendVerdict.EnabledNoSymptomsOptional, false,
            "Sur secteur et sans symptôme : c'est optionnel. La désactiver est une petite assurance contre une " +
            "latence de réveil des périphériques d'entrée, pas un gain de FPS ; le défaut convient tant que rien " +
            "ne coupe." + Guidance);
    }
}
