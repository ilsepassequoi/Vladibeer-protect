namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Politique du jeu vis-à-vis de la résolution SOCD / « Snap Tap ».</summary>
public enum SocdGamePolicy
{
    /// <summary>Le ou les jeux joués INTERDISENT la fonction (risque de bannissement).</summary>
    Banned,
    /// <summary>Le ou les jeux joués AUTORISENT explicitement la fonction.</summary>
    Allowed,
    /// <summary>Politique non vérifiée.</summary>
    Unknown
}

/// <summary>Verdict sur la fonction SOCD / « Snap Tap » du clavier.</summary>
public enum SnapTapSocdVerdict
{
    /// <summary>Fonction désactivée : aucun risque de bannissement.</summary>
    DisabledNoBanRisk,
    /// <summary>Activée alors que le jeu l'interdit : la désactiver (risque de bannissement).</summary>
    EnabledButBannedDisable,
    /// <summary>Activée et le jeu l'autorise : préférence légitime, les règles peuvent changer.</summary>
    EnabledAllowedPreference,
    /// <summary>Activée mais politique non vérifiée : vérifier avant de jouer en ligne.</summary>
    EnabledPolicyUnknownVerify
}

/// <summary>Bilan de la fonction SOCD / « Snap Tap » + conseil guidé.</summary>
public sealed record SnapTapSocdAdvice(
    SnapTapSocdVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, du point de vue de l'INTÉGRITÉ (risque de bannissement), sur la fonction de résolution
/// SOCD (directions cardinales opposées simultanées) — commercialisée sous les noms « Snap Tap », « Rappy
/// Snappy » ou « null bind » —, d'après son activation sur le clavier/firmware et la politique du ou des jeux
/// joués (spec fiche 67 — périphériques + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>La fonction fait qu'en gardant une touche de direction enfoncée tout en pressant la touche opposée,
/// le clavier enregistre instantanément la DERNIÈRE touche et annule la précédente — ce qui donne un changement
/// de direction instantané (contre-strafe « parfait »).</item>
/// <item>C'est un avantage mécanique RÉEL de déplacement, mais il est largement considéré comme une
/// automatisation : Valve l'a INTERDIT dans CS2 (annulation SOCD / « null bind ») et Riot a interdit « Snap
/// Tap » / SOCD dans Valorant. L'utiliser dans ces titres peut entraîner un BANNISSEMENT.</item>
/// <item>Ce n'est donc PAS une optimisation recommandée. Là où le jeu l'autorise explicitement, c'est une
/// préférence, mais les règles évoluent.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un comportement d'entrée, pas de la
/// cadence. L'application n'active JAMAIS cette fonction : elle informe du risque. On ne la présente pas comme
/// un « boost » : le risque de bannissement prime sur l'avantage de déplacement. Distinct de
/// <see cref="KeyboardRolloverAdvisor"/> (NKRO / anti-ghosting, capacité matérielle légitime). Réglage du
/// clavier/firmware, guidé et réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class SnapTapSocdAdvisor
{
    private const string Guidance =
        " Réglage du clavier / firmware (logiciel du fabricant), guidé et réversible ; l'application ne modifie " +
        "rien et ne l'active jamais. C'est un comportement d'entrée, pas de la performance : aucune promesse de " +
        "FPS.";

    public static SnapTapSocdAdvice Advise(bool featureEnabled, SocdGamePolicy policy)
    {
        if (!featureEnabled)
        {
            return new SnapTapSocdAdvice(SnapTapSocdVerdict.DisabledNoBanRisk, false,
                "Fonction SOCD / « Snap Tap » désactivée : aucun risque de bannissement. Ce n'est de toute façon " +
                "pas une optimisation, et elle est interdite dans les grands titres compétitifs (CS2, Valorant)." +
                Guidance);
        }

        switch (policy)
        {
            case SocdGamePolicy.Banned:
                return new SnapTapSocdAdvice(SnapTapSocdVerdict.EnabledButBannedDisable, true,
                    "Fonction SOCD / « Snap Tap » ACTIVÉE alors que le jeu l'INTERDIT : désactivez-la. Le risque " +
                    "de bannissement l'emporte largement sur l'avantage de déplacement ; ce n'est pas une " +
                    "optimisation." + Guidance);

            case SocdGamePolicy.Allowed:
                return new SnapTapSocdAdvice(SnapTapSocdVerdict.EnabledAllowedPreference, false,
                    "Fonction SOCD / « Snap Tap » activée et le jeu l'autorise explicitement : c'est une " +
                    "préférence légitime dans ce cadre. Gardez à l'esprit que les règles anti-triche évoluent — " +
                    "revérifiez la politique du jeu régulièrement." + Guidance);

            default: // Unknown
                return new SnapTapSocdAdvice(SnapTapSocdVerdict.EnabledPolicyUnknownVerify, true,
                    "Fonction SOCD / « Snap Tap » activée mais la politique du jeu n'est pas vérifiée : avant de " +
                    "jouer en ligne, vérifiez si votre jeu l'interdit. Les grands titres (CS2, Valorant) " +
                    "l'interdisent et peuvent bannir." + Guidance);
        }
    }
}
