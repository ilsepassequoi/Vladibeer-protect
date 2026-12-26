using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la fonction Windows 11 « Optimisations pour les jeux fenêtrés ».</summary>
public enum WindowedGameOptimizationsVerdict
{
    /// <summary>Fonction indisponible (Windows trop ancien) : le fenêtré garde l'ancien chemin de composition.</summary>
    NotAvailableOlderWindows,
    /// <summary>Disponible mais désactivée : l'activer apporte le modèle de retournement au fenêtré/sans bordure.</summary>
    AvailableEnableRecommended,
    /// <summary>Déjà activée : le fenêtré bénéficie du modèle de retournement (proche du plein écran exclusif).</summary>
    AlreadyEnabled
}

/// <summary>Bilan de la fonction « Optimisations pour les jeux fenêtrés » + conseil guidé.</summary>
public sealed record WindowedGameOptimizationsAdvice(
    WindowedGameOptimizationsVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la fonction Windows 11 « Optimisations pour les jeux fenêtrés » (modèle de
/// retournement/flip model appliqué au jeu en fenêtré ou sans bordure), d'après sa disponibilité, son état et
/// le scénario (spec fiche 65 — mode de rendu + règle de vérité fiche 00). Complément MODERNE de
/// <c>GameRenderModeRule</c> (fiche 65) : celle-ci conseille le plein écran exclusif pour contourner le
/// compositeur de bureau (DWM) ; sur Windows 11 récent, cette fonction apporte au fenêtré/sans bordure le même
/// chemin de présentation à faible latence (modèle de retournement) plus la VRR et l'Auto-HDR, ce qui RÉDUIT
/// l'écart avec le plein écran exclusif.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Fonction indisponible (Windows trop ancien) : le fenêtré repasse par l'ancien chemin de composition,
/// plus latent ; le plein écran exclusif reste alors la voie à faible latence (cf. <c>GameRenderModeRule</c>).</item>
/// <item>Disponible mais désactivée : l'activer donne au fenêtré/sans bordure le modèle de retournement (faible
/// latence) + VRR, tout en gardant le confort d'alt-tab. À activer.</item>
/// <item>Déjà activée : le fenêtré est proche du plein écran exclusif ; en compétition pure, l'exclusif peut
/// garder un ultime avantage marginal, mais l'écart est désormais faible.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée ; cadré en latence/VRR/confort, pas en
/// nombre d'images. Le changement n'est suggéré que lorsque la fonction est disponible mais désactivée.
/// Réglage guidé (Paramètres d'affichage graphiques de Windows, par application) ; l'application ne modifie
/// rien et ne touche ni aux fichiers de jeu ni à l'anti-triche. Le scénario n'ajuste que la formulation.</para>
/// </summary>
public static class WindowedGameOptimizationsAdvisor
{
    private const string Guidance =
        " Réglage guidé (Paramètres > Affichage > Graphiques de Windows, par application) ; l'application ne " +
        "modifie rien et ne touche ni aux fichiers de jeu ni à l'anti-triche. Aucune promesse de FPS.";

    public static WindowedGameOptimizationsAdvice Advise(
        bool featureAvailable, bool featureEnabled, UsageScenario scenario)
    {
        if (!featureAvailable)
        {
            return new WindowedGameOptimizationsAdvice(
                WindowedGameOptimizationsVerdict.NotAvailableOlderWindows, false,
                "Votre version de Windows n'offre pas « Optimisations pour les jeux fenêtrés » : en fenêtré ou " +
                "sans bordure, le jeu repasse par l'ancien chemin de composition du bureau, plus latent. Le " +
                "plein écran exclusif reste alors la voie à faible latence (cf. conseil de mode de rendu)." +
                Guidance);
        }

        bool latencyFocused = scenario is UsageScenario.Competitive or UsageScenario.Mixed;

        if (featureEnabled)
        {
            string puristNote = latencyFocused
                ? " En compétition pure, le plein écran exclusif peut garder un ultime avantage marginal, mais " +
                  "l'écart est désormais faible."
                : string.Empty;
            return new WindowedGameOptimizationsAdvice(
                WindowedGameOptimizationsVerdict.AlreadyEnabled, false,
                "« Optimisations pour les jeux fenêtrés » est déjà active : votre jeu en fenêtré/sans bordure " +
                "bénéficie du modèle de retournement (faible latence) et de la VRR, au plus près du plein écran " +
                "exclusif, tout en gardant le confort d'alt-tab." + puristNote + Guidance);
        }

        return new WindowedGameOptimizationsAdvice(
            WindowedGameOptimizationsVerdict.AvailableEnableRecommended, true,
            "« Optimisations pour les jeux fenêtrés » est disponible mais désactivée. L'activer donne au jeu en " +
            "fenêtré/sans bordure le modèle de retournement (faible latence) plus la VRR et l'Auto-HDR, tout en " +
            "gardant le confort d'alt-tab — cela réduit l'écart avec le plein écran exclusif sans en imposer les " +
            "contraintes." + Guidance);
    }
}
