namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le périphérique de communication par défaut (vs périphérique par défaut).</summary>
public enum DefaultCommunicationDeviceVerdict
{
    /// <summary>Les deux défauts pointent le même périphérique : idéal.</summary>
    SameDeviceIdeal,
    /// <summary>Séparation voulue (jeu / voix sur des sorties différentes) : configuration valable.</summary>
    IntentionalSplitFine,
    /// <summary>Séparation non voulue : aligner les deux défauts sur le même périphérique.</summary>
    UnintendedSplitAlign
}

/// <summary>Bilan du périphérique de communication par défaut + conseil guidé.</summary>
public sealed record DefaultCommunicationDeviceAdvice(
    DefaultCommunicationDeviceVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la distinction, dans les paramètres de son de Windows, entre le PÉRIPHÉRIQUE PAR
/// DÉFAUT (tous les sons) et le PÉRIPHÉRIQUE DE COMMUNICATION PAR DÉFAUT (utilisé par les applications qui
/// détectent un appel / de la voix), selon qu'ils pointent le même périphérique et que l'éventuelle
/// séparation soit voulue (spec fiche 71 — audio + règle de vérité fiche 00).
///
/// <para>Position honnête : avec un seul casque/sortie pour jouer, mieux vaut régler les DEUX défauts sur le
/// MÊME périphérique — ainsi le son du jeu et le chat vocal sortent au même endroit et rien n'est redirigé à
/// l'improviste. Si les deux diffèrent sans intention, des applications (chat vocal, navigateur détectant un
/// appel) utilisent l'autre sortie et le son « part au mauvais endroit ». Une séparation VOULUE (jeu sur le
/// casque, voix sur les enceintes) reste une configuration valable.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un sujet de ROUTAGE audio, pas de
/// cadence. Guidé (paramètres de son de Windows) ; l'application ne modifie rien. L'atténuation automatique
/// du volume quand une application de communication est active relève de
/// <see cref="CommunicationsDuckingAdvisor"/> ; pour le choix de la sortie casque, voir
/// <see cref="HeadsetAudioConnectionAdvisor"/>.</para>
/// </summary>
public static class DefaultCommunicationDeviceAdvisor
{
    private const string Guidance =
        " Réglage guidé (paramètres de son de Windows) ; l'application ne modifie rien. Sujet de routage " +
        "audio, pas de cadence : aucune promesse de FPS.";

    public static DefaultCommunicationDeviceAdvice Advise(bool sameDeviceForBoth, bool intentionalSplit)
    {
        if (sameDeviceForBoth)
        {
            return new DefaultCommunicationDeviceAdvice(DefaultCommunicationDeviceVerdict.SameDeviceIdeal, false,
                "Le périphérique par défaut et le périphérique de communication par défaut pointent le même " +
                "appareil : le son du jeu et le chat vocal sortent au même endroit, rien n'est redirigé à " +
                "l'improviste. C'est l'idéal, rien à changer." + Guidance);
        }

        if (intentionalSplit)
        {
            return new DefaultCommunicationDeviceAdvice(DefaultCommunicationDeviceVerdict.IntentionalSplitFine,
                false,
                "Les deux défauts diffèrent, mais c'est voulu (par exemple jeu sur le casque, voix sur les " +
                "enceintes) : configuration valable, gardez-la. Sachez simplement que les applications qui " +
                "détectent un appel suivent le périphérique de communication." + Guidance);
        }

        return new DefaultCommunicationDeviceAdvice(DefaultCommunicationDeviceVerdict.UnintendedSplitAlign, true,
            "Le périphérique par défaut et le périphérique de communication par défaut diffèrent sans que ce " +
            "soit voulu : des applications (chat vocal, navigateur détectant un appel) utiliseront l'autre " +
            "sortie, d'où l'impression que le son « part au mauvais endroit ». Réglez les deux défauts sur le " +
            "même périphérique, sauf si vous souhaitez justement les séparer." + Guidance);
    }
}
