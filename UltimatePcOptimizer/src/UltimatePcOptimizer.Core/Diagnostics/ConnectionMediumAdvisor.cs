using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>How the machine reaches the network.</summary>
public enum ConnectionMedium
{
    /// <summary>Wired Ethernet.</summary>
    Ethernet,

    /// <summary>Wireless (Wi-Fi).</summary>
    WiFi,

    /// <summary>Could not be determined.</summary>
    Unknown
}

/// <summary>
/// Pure, guided advice on the network medium (spec fiches 82/83). For the competitive and
/// streaming audience a wired link matters: Ethernet gives lower and far steadier latency than
/// Wi-Fi, which adds jitter and the occasional dropped packet. This advisor only reasons about
/// a medium it is told; detecting the medium is a Windows step and is marked 🔲.
///
/// <para>Honesty (fiche 00): GUIDED only — it never changes a network setting, never disables
/// an adapter. It frames the benefit as latency/jitter stability, never as an FPS gain. When
/// a wired link is impossible it gives realistic fallbacks (5 GHz, closer to the router, router
/// QoS/SQM) rather than pretending Wi-Fi can match a cable.</para>
/// </summary>
public static class ConnectionMediumAdvisor
{
    /// <summary>Advises on the medium for the given <paramref name="scenario"/>.</summary>
    public static ConnectionMediumAdvice Advise(ConnectionMedium medium, UsageScenario scenario)
    {
        bool latencySensitive = scenario is UsageScenario.Competitive or UsageScenario.Mixed or UsageScenario.Streaming;

        if (medium == ConnectionMedium.Ethernet)
        {
            return new ConnectionMediumAdvice(
                medium, WiredRecommended: false, AlreadyIdeal: true,
                "Connexion filaire (Ethernet) : idéale pour le jeu compétitif et le streaming — " +
                "latence plus basse et plus régulière que le Wi-Fi. Rien à changer de ce côté.");
        }

        if (medium == ConnectionMedium.WiFi)
        {
            if (latencySensitive)
            {
                return new ConnectionMediumAdvice(
                    medium, WiredRecommended: true, AlreadyIdeal: false,
                    "Le Wi-Fi ajoute de la gigue et des pertes ponctuelles. Pour cet usage, une " +
                    "connexion filaire (Ethernet) est recommandée. Si le câble est impossible, " +
                    "privilégiez la bande 5 GHz, rapprochez-vous du routeur et activez la QoS/SQM " +
                    "sur le routeur. Ce conseil est guidé : l'application ne modifie pas le réseau.");
            }

            return new ConnectionMediumAdvice(
                medium, WiredRecommended: false, AlreadyIdeal: false,
                "Le Wi-Fi convient pour un usage général. Une connexion filaire reste préférable " +
                "pour une latence plus stable, mais ce n'est pas indispensable ici.");
        }

        return new ConnectionMediumAdvice(
            medium, WiredRecommended: false, AlreadyIdeal: false,
            "Type de connexion non déterminé. En jeu compétitif, vérifiez que vous êtes en filaire " +
            "(Ethernet) plutôt qu'en Wi-Fi pour une latence plus régulière.");
    }
}

/// <summary>Result of <see cref="ConnectionMediumAdvisor.Advise"/>.</summary>
/// <param name="Medium">The medium the advice is based on.</param>
/// <param name="WiredRecommended">True when switching to a wired link is actively recommended.</param>
/// <param name="AlreadyIdeal">True when the medium is already the ideal one (wired).</param>
/// <param name="Advice">Honest, guided, user-facing text.</param>
public sealed record ConnectionMediumAdvice(
    ConnectionMedium Medium,
    bool WiredRecommended,
    bool AlreadyIdeal,
    string Advice);
