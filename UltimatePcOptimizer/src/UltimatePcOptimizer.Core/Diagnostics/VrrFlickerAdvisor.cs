namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le scintillement de luminosité sous synchronisation adaptative (VRR).</summary>
public enum VrrFlickerVerdict
{
    /// <summary>VRR désactivée : ce scintillement ne s'applique pas.</summary>
    VrrOffNotApplicable,
    /// <summary>VRR active, aucun scintillement observé : rien à faire.</summary>
    NoFlickerNothingToDo,
    /// <summary>Scintillement observé sans limite de fréquence d'images : plafonner pour stabiliser.</summary>
    CapFramerate,
    /// <summary>Scintillement persistant malgré une limite : limite de la dalle, désactiver la VRR par titre.</summary>
    PanelLimitationDisableForTitle
}

/// <summary>Bilan du scintillement VRR + conseil guidé.</summary>
public sealed record VrrFlickerAdvice(
    VrrFlickerVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur le scintillement de luminosité qui peut apparaître sous
/// synchronisation adaptative (G-Sync / FreeSync / VRR), d'après l'activation de la VRR, l'observation d'un
/// scintillement et la présence d'une limite de fréquence d'images (spec fiche 23/24 — écran + règle de vérité
/// fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Sur certaines dalles (VA, certains OLED), quand la fréquence d'images VARIE vite — menus, écrans de
/// chargement, chutes brutales — la VRR fait varier la fréquence de la dalle et peut provoquer un
/// SCINTILLEMENT de luminosité visible. C'est une caractéristique de la dalle, pas une erreur de réglage.</item>
/// <item>La parade est de garder la fréquence d'images STABLE dans la fenêtre VRR : la plafonner (un peu sous
/// la fréquence max) et la plafonner aussi dans les menus / écrans de chargement, où les écarts sont les
/// pires.</item>
/// <item>Si le scintillement persiste malgré la limite, c'est une limite de la dalle : désactiver la VRR pour
/// les titres les plus touchés est le dernier recours.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — la parade PLAFONNE la fréquence d'images (elle
/// ne l'augmente pas), il s'agit de stabilité de la luminosité, pas de cadence. Piloté par le symptôme : sans
/// scintillement observé, on ne touche pas à la VRR « par précaution ». Distinct de
/// <see cref="AdaptiveSyncAdvisor"/> (ACTIVER la VRR contre le tearing) et de
/// <see cref="BacklightStrobingAdvisor"/> (netteté en mouvement). Réglages guidés et réversibles ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class VrrFlickerAdvisor
{
    private const string Guidance =
        " Réglages guidés et réversibles (limite de fréquence d'images dans le jeu ou le pilote ; activation " +
        "de la VRR par titre) ; l'application ne modifie rien. La parade plafonne la fréquence d'images, elle " +
        "ne l'augmente pas : aucune promesse de FPS.";

    public static VrrFlickerAdvice Advise(bool vrrEnabled, bool flickerObserved, bool framerateCapped)
    {
        if (!vrrEnabled)
        {
            return new VrrFlickerAdvice(VrrFlickerVerdict.VrrOffNotApplicable, false,
                "Synchronisation adaptative (VRR) désactivée : le scintillement lié à la VRR ne s'applique pas. " +
                "Si vous l'aviez activée contre le tearing, voyez plutôt le conseil de synchronisation " +
                "adaptative." + Guidance);
        }

        if (!flickerObserved)
        {
            return new VrrFlickerAdvice(VrrFlickerVerdict.NoFlickerNothingToDo, false,
                "VRR active et aucun scintillement de luminosité observé : rien à faire. Ne désactivez pas la " +
                "VRR « par précaution » : sans symptôme, elle supprime le tearing sans contrepartie." + Guidance);
        }

        if (!framerateCapped)
        {
            return new VrrFlickerAdvice(VrrFlickerVerdict.CapFramerate, true,
                "Scintillement de luminosité observé sous VRR, sans limite de fréquence d'images : plafonnez la " +
                "fréquence d'images (un peu sous la fréquence maximale) pour la garder stable dans la fenêtre " +
                "VRR, et plafonnez-la aussi dans les menus et les écrans de chargement, où les écarts sont les " +
                "pires." + Guidance);
        }

        return new VrrFlickerAdvice(VrrFlickerVerdict.PanelLimitationDisableForTitle, true,
            "Scintillement persistant malgré une limite de fréquence d'images : c'est une LIMITE de la dalle " +
            "(VA et certains OLED varient en luminosité quand la fréquence change vite). Pour les titres les " +
            "plus touchés, désactiver la VRR pour ce titre est le dernier recours ; ce n'est pas un réglage que " +
            "vous auriez mal configuré." + Guidance);
    }
}
