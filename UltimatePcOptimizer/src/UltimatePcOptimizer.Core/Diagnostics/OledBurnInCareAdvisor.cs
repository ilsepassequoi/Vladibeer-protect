namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'entretien anti-marquage d'une dalle OLED.</summary>
public enum OledBurnInCareVerdict
{
    /// <summary>Dalle non OLED (LCD/IPS/VA) : pas de risque de marquage, rien à faire.</summary>
    NotOledNothingToDo,
    /// <summary>OLED, entretien périodique + habitudes en place : bien protégé.</summary>
    WellProtected,
    /// <summary>OLED, bonnes habitudes mais entretien périodique ignoré : le laisser s'exécuter.</summary>
    EnableMaintenance,
    /// <summary>OLED, entretien en place mais éléments statiques persistants : les atténuer.</summary>
    ReduceStaticElements,
    /// <summary>OLED, ni entretien ni habitudes : activer l'entretien ET réduire les éléments statiques.</summary>
    BothNeeded
}

/// <summary>Bilan de l'entretien anti-marquage OLED + conseil guidé.</summary>
public sealed record OledBurnInCareAdvice(
    OledBurnInCareVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la PRÉVENTION du marquage (burn-in / rémanence) d'une dalle OLED, d'après le type de
/// dalle, le fait de laisser s'exécuter l'entretien périodique intégré (rafraîchissement de pixels / de la
/// dalle) et la présence d'habitudes réduisant les éléments statiques (spec fiche 23 — écran + règle de vérité
/// fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Les dalles OLED risquent un marquage PERMANENT quand un élément lumineux STATIQUE reste affiché
/// longtemps (ATH/HUD, barre des tâches, tableau de score, logo de chaîne).</item>
/// <item>Les parades sont l'entretien intégré de l'écran (rafraîchissement de pixels / décalage de pixels, à
/// LAISSER s'exécuter) et des habitudes : masquer automatiquement la barre des tâches, éteindre l'écran au
/// repos, varier le contenu, limiter la luminosité des éléments statiques.</item>
/// <item>C'est de la LONGÉVITÉ de la dalle, pas de la performance ; c'est PRÉVENTIF — un marquage permanent ne
/// se « répare » pas.</item>
/// <item>Sans objet sur LCD/IPS/VA (pas de risque de marquage).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de préserver la dalle, pas d'un
/// levier de performance. Distinct de <see cref="MonitorOverdriveAdvisor"/> (temps de réponse des pixels) et de
/// <see cref="BacklightStrobingAdvisor"/> (netteté en mouvement). Réglages guidés et réversibles ; l'application
/// ne modifie rien.</para>
/// </summary>
public static class OledBurnInCareAdvisor
{
    private const string Guidance =
        " Réglages guidés et réversibles (menu/OSD de l'écran pour l'entretien et l'atténuation des logos ; " +
        "Paramètres Windows pour le masquage de la barre des tâches et l'extinction de l'écran au repos) ; " +
        "l'application ne modifie rien. Il s'agit de longévité de la dalle, pas de performance : aucune promesse " +
        "de FPS.";

    public static OledBurnInCareAdvice Advise(
        bool isOled, bool pixelRefreshMaintenanceRun, bool staticElementsMinimized)
    {
        if (!isOled)
        {
            return new OledBurnInCareAdvice(OledBurnInCareVerdict.NotOledNothingToDo, false,
                "Dalle non OLED (LCD/IPS/VA) : aucun risque de marquage, rien à faire côté entretien OLED." +
                Guidance);
        }

        if (pixelRefreshMaintenanceRun && staticElementsMinimized)
        {
            return new OledBurnInCareAdvice(OledBurnInCareVerdict.WellProtected, false,
                "Dalle OLED : l'entretien périodique intégré s'exécute et les éléments statiques sont déjà " +
                "limités. C'est la bonne hygiène anti-marquage, rien à changer." + Guidance);
        }

        if (!pixelRefreshMaintenanceRun && staticElementsMinimized)
        {
            return new OledBurnInCareAdvice(OledBurnInCareVerdict.EnableMaintenance, true,
                "Dalle OLED : bonnes habitudes sur les éléments statiques, mais l'entretien périodique intégré " +
                "(rafraîchissement de pixels / de la dalle) est ignoré. Laissez-le s'exécuter : il efface les " +
                "débuts de rémanence." + Guidance);
        }

        if (pixelRefreshMaintenanceRun && !staticElementsMinimized)
        {
            return new OledBurnInCareAdvice(OledBurnInCareVerdict.ReduceStaticElements, true,
                "Dalle OLED : l'entretien périodique s'exécute, mais des éléments lumineux statiques restent " +
                "affichés longtemps. Masquez automatiquement la barre des tâches, éteignez l'écran au repos et " +
                "limitez la luminosité des éléments statiques (ATH/HUD, logos)." + Guidance);
        }

        return new OledBurnInCareAdvice(OledBurnInCareVerdict.BothNeeded, true,
            "Dalle OLED : ni l'entretien périodique intégré n'est laissé s'exécuter, ni les éléments statiques " +
            "ne sont limités. Activez les deux : laissez le rafraîchissement de pixels se faire ET réduisez les " +
            "éléments lumineux statiques (barre des tâches masquée, écran éteint au repos, logos atténués)." +
            Guidance);
    }
}
