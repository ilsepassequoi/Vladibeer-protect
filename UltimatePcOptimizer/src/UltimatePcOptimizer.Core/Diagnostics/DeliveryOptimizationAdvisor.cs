using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Mode de partage (peering) de l'Optimisation de distribution Windows, normalisé depuis le réglage
/// « Autoriser les téléchargements depuis d'autres PC » (DODownloadMode).
/// </summary>
public enum DeliveryOptimizationPeering
{
    /// <summary>Mode non lisible / non détecté.</summary>
    Unknown,
    /// <summary>Aucun partage pair-à-pair (HTTP seul / simple / bypass) : pas d'envoi en arrière-plan.</summary>
    Off,
    /// <summary>Partage limité au réseau local : reste interne, n'utilise pas le montant internet.</summary>
    LanOnly,
    /// <summary>Partage étendu à Internet : le PC peut envoyer des morceaux de mises à jour à d'autres PC en ligne.</summary>
    Internet
}

/// <summary>Verdict sur l'Optimisation de distribution vis-à-vis de la bande passante montante.</summary>
public enum DeliveryOptimizationVerdict
{
    /// <summary>Mode inconnu : rien à conseiller.</summary>
    Unknown,
    /// <summary>Off ou LAN seul : aucun envoi internet en arrière-plan, rien à changer.</summary>
    NoInternetUpload,
    /// <summary>Partage internet actif en streaming/mixte : à désactiver pour réserver le montant au direct.</summary>
    DisableInternetPeeringForStreaming,
    /// <summary>Partage internet actif hors streaming : impact généralement mineur, changement optionnel.</summary>
    InternetPeeringMinorForNonStreaming
}

/// <summary>Bilan de l'Optimisation de distribution + conseil guidé.</summary>
public sealed record DeliveryOptimizationAdvice(
    DeliveryOptimizationVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'Optimisation de distribution Windows (Delivery Optimization) — le partage
/// pair-à-pair des mises à jour Windows/Store — selon le scénario d'usage (spec fiches 82/87/88, réseau).
/// Quand le partage est étendu à Internet, le PC peut ENVOYER des morceaux de mises à jour à d'autres PC en
/// ligne en arrière-plan, ce qui dispute la bande passante MONTANTE — un vrai sujet pour un streamer, dont le
/// direct dépend du montant. Complément de <see cref="UploadHeadroomAdvisor"/> (qui compare débit choisi vs
/// montant mesuré) : ici on vise un CONSOMMATEUR de fond du montant.
///
/// <para><b>Honnêteté (fiche 00) :</b> cela concerne la bande passante montante, PAS les FPS. Le partage
/// LOCAL (LAN) reste interne et n'utilise pas le montant internet — on ne le signale donc pas comme un
/// problème. Hors streaming, l'envoi internet est généralement bridé et sporadique : impact usuellement
/// mineur, le changement reste optionnel. L'application ne modifie pas le réglage : elle oriente, de façon
/// guidée et réversible, vers Paramètres → Windows Update → Optimisation de distribution. Mode non détecté →
/// inconnu, jamais un faux conseil.</para>
/// </summary>
public static class DeliveryOptimizationAdvisor
{
    private const string Guidance =
        " Réglage guidé : Paramètres → Windows Update → Optimisation de distribution → « Autoriser les " +
        "téléchargements depuis d'autres PC ». L'application ne modifie rien. Aucune promesse de FPS.";

    public static DeliveryOptimizationAdvice Advise(DeliveryOptimizationPeering peering, UsageScenario scenario)
    {
        if (peering == DeliveryOptimizationPeering.Unknown)
        {
            return new DeliveryOptimizationAdvice(DeliveryOptimizationVerdict.Unknown, false,
                "Mode d'Optimisation de distribution non détecté : impossible de dire si le partage est étendu à " +
                "Internet. Rien à conseiller tant que le mode n'est pas connu. Aucune promesse de FPS.");
        }

        if (peering is DeliveryOptimizationPeering.Off or DeliveryOptimizationPeering.LanOnly)
        {
            var detail = peering == DeliveryOptimizationPeering.Off
                ? "Le partage pair-à-pair est désactivé : aucun envoi de mises à jour en arrière-plan."
                : "Le partage est limité au réseau local : il reste interne et n'utilise pas votre bande passante " +
                  "montante internet.";
            return new DeliveryOptimizationAdvice(DeliveryOptimizationVerdict.NoInternetUpload, false,
                detail + " Rien à changer côté montant." + Guidance);
        }

        // peering == Internet
        bool streaming = scenario is UsageScenario.Streaming or UsageScenario.Mixed;
        if (streaming)
        {
            return new DeliveryOptimizationAdvice(DeliveryOptimizationVerdict.DisableInternetPeeringForStreaming, true,
                "Le partage est étendu à Internet : votre PC peut envoyer des morceaux de mises à jour à d'autres " +
                "PC en ligne en arrière-plan, ce qui dispute la bande passante montante à votre direct. Pour le " +
                "streaming, passez « Autoriser les téléchargements depuis d'autres PC » sur « Les PC de mon réseau " +
                "local » (ou désactivez-le) afin de réserver le montant au stream. Cela concerne le montant, pas " +
                "les FPS. Guidé et réversible." + Guidance);
        }

        return new DeliveryOptimizationAdvice(DeliveryOptimizationVerdict.InternetPeeringMinorForNonStreaming, false,
            "Le partage est étendu à Internet : le PC peut envoyer des morceaux de mises à jour à d'autres PC en " +
            "ligne. Hors streaming, cet envoi est généralement bridé et sporadique — impact usuellement mineur. " +
            "Vous pouvez tout de même préférer « Les PC de mon réseau local » pour éviter tout envoi internet en " +
            "arrière-plan ; changement optionnel." + Guidance);
    }
}
