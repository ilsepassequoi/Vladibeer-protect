using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict du conseiller de synchronisation adaptative (G-SYNC / FreeSync / VRR).</summary>
public enum AdaptiveSyncVerdict
{
    /// <summary>L'écran ou le GPU n'annonce pas de synchronisation adaptative : rien à activer.</summary>
    NotSupported,

    /// <summary>Prise en charge mais désactivée : activation conseillée (guidée).</summary>
    EnableRecommended,

    /// <summary>Déjà active : configuration idéale.</summary>
    AlreadyEnabled
}

/// <summary>
/// Conseiller sur la synchronisation adaptative (G-SYNC / FreeSync / VRR) — thème affichage
/// (section F). Quand l'écran et le GPU la prennent en charge, l'activer supprime le tearing et
/// régularise le rythme d'affichage à l'intérieur de la plage de fréquences, sans ajouter de
/// latence notable. C'est un confort visuel et de régularité, <b>pas</b> un gain de FPS.
///
/// <para>Logique pure : il raisonne sur des capacités lues ailleurs (écran + pilote, côté Windows,
/// marqué 🔲). L'action reste <b>guidée et réversible</b> (réglage pilote/écran) — l'application ne
/// change rien d'elle-même. Conseil honnête et cohérent avec la limite de FPS : pour rester dans la
/// plage VRR et garder une latence minimale, on plafonne les FPS un peu sous la fréquence maximale
/// de l'écran (voir <see cref="UltimatePcOptimizer.Core.Rules.Catalog.FpsCapAdvisorRule"/>).</para>
/// </summary>
public static class AdaptiveSyncAdvisor
{
    /// <summary>
    /// Conseille sur la synchronisation adaptative pour le scénario <paramref name="scenario"/>.
    /// </summary>
    /// <param name="supported">L'écran et le GPU annoncent G-SYNC / FreeSync / VRR.</param>
    /// <param name="enabled">La synchronisation adaptative est actuellement activée.</param>
    /// <param name="scenario">Profil d'usage.</param>
    public static AdaptiveSyncAdvice Advise(bool supported, bool enabled, UsageScenario scenario)
    {
        if (!supported)
        {
            return new AdaptiveSyncAdvice(
                AdaptiveSyncVerdict.NotSupported, ChangeRecommended: false, supported, enabled, scenario,
                "Votre combinaison écran + GPU n'annonce pas de synchronisation adaptative " +
                "(G-SYNC / FreeSync / VRR). Il n'y a rien à activer. La détection réelle des capacités " +
                "reste côté Windows/pilote.");
        }

        bool latencyFocused = scenario is UsageScenario.Competitive or UsageScenario.Mixed;
        string capNote = latencyFocused
            ? " En compétition, associez-la à une limite de FPS un peu sous la fréquence maximale de " +
              "l'écran : les images restent dans la plage VRR et la latence reste minimale."
            : " Pour en tirer le meilleur, plafonnez les FPS un peu sous la fréquence maximale de " +
              "l'écran afin de rester dans la plage VRR.";

        if (enabled)
        {
            return new AdaptiveSyncAdvice(
                AdaptiveSyncVerdict.AlreadyEnabled, ChangeRecommended: false, supported, enabled, scenario,
                "La synchronisation adaptative est déjà active : elle supprime le tearing et régularise " +
                "l'affichage dans sa plage de fréquences. Elle n'augmente pas les FPS." + capNote);
        }

        return new AdaptiveSyncAdvice(
            AdaptiveSyncVerdict.EnableRecommended, ChangeRecommended: true, supported, enabled, scenario,
            "Votre écran gère la synchronisation adaptative (G-SYNC / FreeSync / VRR) mais elle est " +
            "désactivée. L'activer supprime le tearing et régularise le rythme des images sans ajouter " +
            "de latence notable — c'est un confort visuel, pas un gain de FPS. Réglage guidé et " +
            "réversible (pilote/écran) ; l'application ne le fait pas à votre place." + capNote);
    }
}

/// <summary>Résultat de <see cref="AdaptiveSyncAdvisor.Advise"/>.</summary>
/// <param name="Verdict">NotSupported / EnableRecommended / AlreadyEnabled.</param>
/// <param name="ChangeRecommended">Vrai seulement quand l'activation est activement conseillée.</param>
/// <param name="Supported">La prise en charge annoncée prise en compte.</param>
/// <param name="Enabled">L'état actuel pris en compte.</param>
/// <param name="Scenario">Le profil d'usage pris en compte.</param>
/// <param name="Advice">Explication honnête, guidée, destinée à l'utilisateur.</param>
public sealed record AdaptiveSyncAdvice(
    AdaptiveSyncVerdict Verdict,
    bool ChangeRecommended,
    bool Supported,
    bool Enabled,
    UsageScenario Scenario,
    string Advice);
