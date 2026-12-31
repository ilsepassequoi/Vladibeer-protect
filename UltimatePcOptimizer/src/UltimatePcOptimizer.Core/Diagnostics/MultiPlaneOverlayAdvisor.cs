namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le Multi-Plane Overlay (MPO) vis-à-vis d'un scintillement signalé.</summary>
public enum MpoVerdict
{
    /// <summary>Aucun symptôme et parade non appliquée : laisser MPO actif (fonctionnalité légitime).</summary>
    NoSymptomsLeaveDefault,
    /// <summary>Symptômes de scintillement signalés, MPO encore actif : essayer la parade documentée.</summary>
    SymptomsTryDisabling,
    /// <summary>Parade appliquée (MPO désactivé) et plus de symptôme : à conserver, à retester après pilote.</summary>
    WorkaroundActiveNoSymptoms,
    /// <summary>Parade appliquée mais symptômes persistants : MPO n'était pas la cause, réactiver et chercher ailleurs.</summary>
    WorkaroundActiveStillSymptoms
}

/// <summary>Bilan du Multi-Plane Overlay + conseil guidé.</summary>
public sealed record MpoAdvice(
    MpoVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le Multi-Plane Overlay (MPO) de Windows — la composition matérielle de plans
/// d'affichage superposés — face à un SYMPTÔME de scintillement signalé (spec fiche affichage 23 /
/// dépannage). Le MPO est une fonctionnalité LÉGITIME (le GPU compose directement les plans d'overlay, ce
/// qui économise du travail et de l'énergie), MAIS certaines combinaisons pilote GPU + Windows + multi-écran
/// ou synchro adaptative ont provoqué, selon les versions, un scintillement, des flashs noirs ou des
/// saccades. La parade documentée est de désactiver le MPO via une valeur de registre
/// (<c>OverlayTestMode</c>) — un contournement CIBLÉ d'un bug de pilote, PAS une optimisation générale.
///
/// <para><b>Honnêteté (fiche 00) :</b> on ne recommande JAMAIS de désactiver le MPO « par précaution » sans
/// symptôme — ce n'est pas un gain de performance, et aucune promesse de FPS n'est faite. Le conseil est
/// piloté par le SYMPTÔME : s'il n'y en a pas, on laisse la fonctionnalité ; si la parade est en place sans
/// effet, on invite à la retirer (ce n'était pas la cause) ; si elle a aidé, on rappelle de la retester après
/// une mise à jour de pilote, car ces bugs sont souvent corrigés. La valeur de registre vit sous HKLM et
/// exige l'administrateur : l'application ne l'écrit pas, elle oriente de façon guidée et réversible. Entrées
/// booléennes toujours valides : pas d'état « inconnu ».</para>
/// </summary>
public static class MultiPlaneOverlayAdvisor
{
    private const string Guidance =
        " La parade est une valeur de registre sous HKLM (GraphicsDrivers\\OverlayTestMode), qui exige " +
        "l'administrateur et un redémarrage ; l'application ne l'écrit pas, elle oriente seulement. " +
        "Aucune promesse de FPS.";

    public static MpoAdvice Advise(bool flickerSymptomsReported, bool mpoWorkaroundApplied)
    {
        if (!mpoWorkaroundApplied)
        {
            if (!flickerSymptomsReported)
            {
                return new MpoAdvice(MpoVerdict.NoSymptomsLeaveDefault, false,
                    "Aucun symptôme de scintillement signalé : laissez le Multi-Plane Overlay (MPO) actif. C'est " +
                    "une fonctionnalité légitime (composition matérielle des plans d'affichage) ; la désactiver " +
                    "« par précaution » n'apporte aucun gain et n'ajoute pas de FPS.");
            }

            return new MpoAdvice(MpoVerdict.SymptomsTryDisabling, true,
                "Des symptômes de scintillement, de flashs noirs ou de saccades ont été signalés : ils " +
                "correspondent à un bug MPO connu sur certaines combinaisons pilote GPU + Windows + multi-écran " +
                "ou synchro adaptative. Essayez la parade documentée (désactiver le MPO) et vérifiez si le " +
                "scintillement disparaît — c'est un contournement ciblé et réversible, à annuler si cela ne " +
                "change rien, pas une optimisation." + Guidance);
        }

        if (!flickerSymptomsReported)
        {
            return new MpoAdvice(MpoVerdict.WorkaroundActiveNoSymptoms, false,
                "La parade est en place (MPO désactivé) et vous ne signalez plus de symptôme : conservez-la si " +
                "elle vous a aidé. Pensez toutefois à la retester après une mise à jour de pilote — ces bugs sont " +
                "souvent corrigés, et réactiver le MPO restaure la fonctionnalité (et son économie de travail)." +
                Guidance);
        }

        return new MpoAdvice(MpoVerdict.WorkaroundActiveStillSymptoms, true,
            "Le MPO est déjà désactivé mais les symptômes persistent : il n'était probablement pas la cause. " +
            "Réactivez-le (retirez la valeur de registre) pour retrouver la fonctionnalité, puis cherchez " +
            "ailleurs — câble ou connecteur, fréquence d'écran, synchro adaptative, ou un autre overlay logiciel." +
            Guidance);
    }
}
