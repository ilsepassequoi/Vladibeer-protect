namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le partage d'un contrôleur/concentrateur USB par des périphériques exigeants.</summary>
public enum UsbControllerSharingVerdict
{
    /// <summary>Pas de contention probable : rien à faire.</summary>
    NoContentionNothingToDo,
    /// <summary>Symptôme signalé mais pas de partage exigeant : la cause est probablement ailleurs.</summary>
    SymptomButNoSharingLookElsewhere,
    /// <summary>Plusieurs périphériques exigeants partagent un contrôleur, sans symptôme : à connaître.</summary>
    SharingNoSymptomAware,
    /// <summary>Partage exigeant + symptôme : redistribuer les périphériques.</summary>
    SharingWithSymptomRedistribute
}

/// <summary>Bilan de partage de contrôleur USB + conseil guidé.</summary>
public sealed record UsbControllerSharingAdvice(
    UsbControllerSharingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur le partage d'un même CONTRÔLEUR ou CONCENTRATEUR USB par
/// plusieurs périphériques exigeants (carte de capture, webcam, DAC/casque USB, SSD externe, dongle sans fil,
/// souris à haute scrutation), d'après le fait que plusieurs de ces périphériques partagent un contrôleur et
/// qu'un symptôme (à-coups d'entrée, grésillement audio USB, pertes d'images en capture) soit observé (spec
/// fiche 67 — périphériques + règle de vérité fiche 00).
///
/// <para>Position honnête (anti-placebo) :
/// <list type="bullet">
/// <item>Tous les périphériques n'ont PAS besoin de leur propre port : une souris et un clavier (faible débit)
/// cohabitent très bien.</item>
/// <item>La contention apparaît surtout quand plusieurs périphériques à HAUT DÉBIT ou sensibles à la latence
/// partagent le même contrôleur, en particulier derrière un concentrateur externe en chaîne.</item>
/// <item>Le correctif n'a de sens qu'en présence d'un symptôme : déplacer le périphérique sensible vers un
/// port ARRIÈRE direct sur un autre contrôleur, sans chaînage par un concentrateur.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de la FIABILITÉ de l'entrée, de
/// l'audio et de la capture, pas de la cadence de rendu. Le changement n'est suggéré qu'en réaction à un
/// symptôme avéré. Distinct de <see cref="UsbSelectiveSuspendAdvisor"/> (mise en veille d'économie des ports
/// USB) et de <see cref="DpcLatencyAdvisor"/> (latence DPC des pilotes) : ici, le partage de BANDE PASSANTE
/// d'un contrôleur. Réglage guidé (réagencer le câblage) ; l'application ne modifie rien.</para>
/// </summary>
public static class UsbControllerSharingAdvisor
{
    private const string Guidance =
        " Réglage guidé, réversible (réagencer le câblage) ; l'application ne modifie rien. Le sujet est la " +
        "fiabilité de l'entrée, de l'audio et de la capture, pas la cadence de rendu : aucune promesse de FPS.";

    public static UsbControllerSharingAdvice Advise(
        bool multipleDemandingDevicesOnOneController, bool symptomObserved)
    {
        if (!multipleDemandingDevicesOnOneController)
        {
            if (symptomObserved)
            {
                return new UsbControllerSharingAdvice(UsbControllerSharingVerdict.SymptomButNoSharingLookElsewhere, false,
                    "Un symptôme est signalé (à-coups d'entrée, grésillement audio USB ou pertes en capture), mais " +
                    "aucun partage exigeant d'un même contrôleur USB n'est constaté : la contention USB n'est " +
                    "probablement pas en cause. Cherchez ailleurs (pilotes, latence DPC, alimentation du port)." +
                    Guidance);
            }

            return new UsbControllerSharingAdvice(UsbControllerSharingVerdict.NoContentionNothingToDo, false,
                "Les périphériques USB sont répartis ou de faible débit : pas de contention probable. Rien à " +
                "faire — tous les périphériques n'ont pas besoin de leur propre port." + Guidance);
        }

        if (symptomObserved)
        {
            return new UsbControllerSharingAdvice(UsbControllerSharingVerdict.SharingWithSymptomRedistribute, true,
                "Plusieurs périphériques exigeants (haut débit ou sensibles à la latence) partagent le même " +
                "contrôleur/concentrateur USB et un symptôme est observé (à-coups d'entrée, grésillement audio USB " +
                "ou pertes en capture) : déplacez le périphérique sensible vers un port arrière direct sur un autre " +
                "contrôleur, sans chaînage par un concentrateur." + Guidance);
        }

        return new UsbControllerSharingAdvice(UsbControllerSharingVerdict.SharingNoSymptomAware, false,
            "Plusieurs périphériques exigeants partagent un contrôleur USB mais aucun symptôme n'est signalé : " +
            "rien à changer. Gardez-le à l'esprit et n'agissez que si des à-coups d'entrée, du grésillement audio " +
            "ou des pertes en capture apparaissent." + Guidance);
    }
}
