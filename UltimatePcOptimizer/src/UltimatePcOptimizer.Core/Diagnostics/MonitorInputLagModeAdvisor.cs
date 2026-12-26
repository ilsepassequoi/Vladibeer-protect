using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le mode « faible latence » / « instantané » de l'écran (réglage OSD).</summary>
public enum MonitorInputLagModeVerdict
{
    /// <summary>L'écran n'expose pas de mode dédié : rien à basculer.</summary>
    NotAvailable,
    /// <summary>Disponible mais désactivé : l'activer réduit la latence d'affichage.</summary>
    AvailableEnableRecommended,
    /// <summary>Déjà activé : bon état.</summary>
    EnabledGood
}

/// <summary>Bilan du mode faible latence de l'écran + conseil guidé.</summary>
public sealed record MonitorInputLagModeAdvice(
    MonitorInputLagModeVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le MODE « FAIBLE LATENCE » / « INSTANTANÉ » de l'ÉCRAN (« Instant Mode »,
/// « Low Input Lag », « Through Mode »... selon les marques), un réglage OSD qui court-circuite une partie du
/// traitement d'image interne de la dalle pour réduire la latence d'affichage, d'après qu'il est exposé et
/// activé, et selon le scénario (spec fiche 23 — affichage + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>L'activer réduit la latence de TRAITEMENT de l'écran — un gain RÉEL et gratuit côté affichage, sans
/// promettre plus d'images.</item>
/// <item>Contrepartie modeste : il peut désactiver certains traitements d'image (lissage, interpolation) ; en
/// jeu c'est généralement ce qu'on veut.</item>
/// <item>Tous les écrans n'exposent pas ce mode (le traitement peut être déjà minimal) : dans ce cas rien à
/// basculer.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la latence d'AFFICHAGE, pas la
/// cadence. Le changement n'est suggéré que si le mode est exposé et désactivé. Distinct du Mode Jeu de WINDOWS
/// (<c>GameModeRule</c>, au niveau du système) et de <see cref="MonitorOverdriveAdvisor"/> (temps de réponse
/// des pixels). Réglage dans le menu de l'ÉCRAN (OSD) : l'application ne peut ni le lire ni le modifier →
/// guidé et réversible. Le scénario n'ajuste que la formulation.</para>
/// </summary>
public static class MonitorInputLagModeAdvisor
{
    private const string Guidance =
        " Réglage dans le menu de l'écran (OSD) : l'application ne peut ni le lire ni le modifier, elle oriente. " +
        "Le sujet est la latence d'affichage, pas la cadence : aucune promesse de FPS.";

    public static MonitorInputLagModeAdvice Advise(bool modeAvailable, bool modeEnabled, UsageScenario scenario)
    {
        if (!modeAvailable)
        {
            return new MonitorInputLagModeAdvice(MonitorInputLagModeVerdict.NotAvailable, false, scenario,
                "L'écran n'expose pas de mode « faible latence » / « instantané » dédié : son traitement " +
                "d'image est probablement déjà minimal, rien à basculer ici." + Guidance);
        }

        if (!modeEnabled)
        {
            string competitiveNote = scenario is UsageScenario.Competitive or UsageScenario.Mixed
                ? " En compétition, cette latence d'affichage en moins est particulièrement utile."
                : string.Empty;

            return new MonitorInputLagModeAdvice(MonitorInputLagModeVerdict.AvailableEnableRecommended, true, scenario,
                "L'écran propose un mode « faible latence » / « instantané » mais il est désactivé : l'activer " +
                "court-circuite une partie du traitement d'image interne et réduit la latence d'affichage — un " +
                "gain réel et gratuit. Il peut désactiver certains traitements (lissage/interpolation), ce qui " +
                "est généralement souhaitable en jeu." + competitiveNote + Guidance);
        }

        return new MonitorInputLagModeAdvice(MonitorInputLagModeVerdict.EnabledGood, false, scenario,
            "Le mode « faible latence » / « instantané » de l'écran est déjà activé : c'est le bon état pour " +
            "le jeu, rien à changer." + Guidance);
    }
}
