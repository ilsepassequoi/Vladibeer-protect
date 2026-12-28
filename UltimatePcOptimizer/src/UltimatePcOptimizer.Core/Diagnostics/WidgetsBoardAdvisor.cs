namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le volet de widgets Windows.</summary>
public enum WidgetsBoardVerdict
{
    /// <summary>Déjà désactivé/masqué : rien à faire.</summary>
    DisabledNothingToDo,
    /// <summary>Utilisé : à garder, activité de fond mineure, sans effet sur la cadence.</summary>
    KeptUsefulMinorBackground,
    /// <summary>Inutilisé + survol accidentel gênant : masquer (confort + léger allègement de fond).</summary>
    DisableDeclutterAndHover,
    /// <summary>Inutilisé mais sans gêne : désactivation optionnelle, aucun impact sur les performances.</summary>
    OptionalDisableUnusedLightBackground
}

/// <summary>Bilan du volet de widgets + conseil guidé.</summary>
public sealed record WidgetsBoardAdvice(
    WidgetsBoardVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur le VOLET DE WIDGETS de Windows 11 (bouton Widgets de la
/// barre des tâches ; « Actualités et champs d'intérêt » sous Windows 10), adossé au processus Windows Web
/// Experience, selon que l'utilisateur s'en sert et que l'ouverture accidentelle au survol le gêne (spec
/// fiche 67 — activité de fond / confort + règle de vérité fiche 00).
///
/// <para>Position honnête : masquer ou désactiver le volet relève surtout du RANGEMENT de l'interface et
/// d'un allègement MINEUR de l'activité de fond (rafraîchissement périodique du flux, ouverture
/// intempestive au survol), ce N'EST PAS une optimisation de performance de jeu : le volet ne s'affiche pas
/// pendant une partie en plein écran, donc le désactiver NE FAIT PAS monter les FPS. À faire si vous ne
/// l'utilisez pas ou si le survol vous dérange ; sans souci de le garder si vous l'aimez.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — confort et activité de fond mineure, pas de
/// cadence en jeu. Guidé (clic droit sur la barre des tâches / Paramètres &gt; Personnalisation &gt; Barre
/// des tâches) et réversible ; l'application ne modifie rien. Distinct de <see cref="FocusAssistAdvisor"/>
/// (notifications) et de <see cref="UltimatePcOptimizer.Core.Rules.Catalog.BackgroundAppsRule"/>
/// (autorisations d'exécution en arrière-plan des applications).</para>
/// </summary>
public static class WidgetsBoardAdvisor
{
    private const string Guidance =
        " Réglage guidé (clic droit sur la barre des tâches, ou Paramètres > Personnalisation > Barre des " +
        "tâches) et réversible ; l'application ne modifie rien. Confort / activité de fond, jamais la " +
        "cadence : aucune promesse de FPS.";

    public static WidgetsBoardAdvice Advise(bool widgetsEnabled, bool userUsesWidgets, bool accidentalHoverBothers)
    {
        if (!widgetsEnabled)
        {
            return new WidgetsBoardAdvice(WidgetsBoardVerdict.DisabledNothingToDo, false,
                "Le volet de widgets est déjà désactivé ou masqué : rien à faire. Ce n'était de toute façon " +
                "pas un levier de performance en jeu." + Guidance);
        }

        if (userUsesWidgets)
        {
            return new WidgetsBoardAdvice(WidgetsBoardVerdict.KeptUsefulMinorBackground, false,
                "Vous utilisez le volet de widgets : gardez-le. Son rafraîchissement de flux en arrière-plan " +
                "est mineur et il ne s'affiche pas pendant une partie en plein écran, donc il n'a aucun " +
                "impact sur la cadence." + Guidance);
        }

        if (accidentalHoverBothers)
        {
            return new WidgetsBoardAdvice(WidgetsBoardVerdict.DisableDeclutterAndHover, true,
                "Vous ne l'utilisez pas et l'ouverture accidentelle au survol vous gêne : masquez/désactivez " +
                "le volet de widgets. Cela dégage l'interface, supprime l'ouverture intempestive et allège " +
                "un peu l'activité de fond — ce n'est pas un gain de FPS." + Guidance);
        }

        return new WidgetsBoardAdvice(WidgetsBoardVerdict.OptionalDisableUnusedLightBackground, false,
            "Vous ne l'utilisez pas mais il ne vous dérange pas : le désactiver est optionnel (léger " +
            "rangement et activité de fond en moins), sans aucun impact sur les performances dans un sens " +
            "comme dans l'autre." + Guidance);
    }
}
