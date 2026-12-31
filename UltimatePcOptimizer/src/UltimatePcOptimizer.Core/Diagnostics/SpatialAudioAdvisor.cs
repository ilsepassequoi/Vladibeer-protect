using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Mode de son spatial actif sur le périphérique de sortie (réglage « Son spatial » de Windows).</summary>
public enum SpatialAudioMode
{
    /// <summary>Aucun son spatial : rendu stéréo natif.</summary>
    Off,
    /// <summary>Windows Sonic pour casque (virtualisation gratuite intégrée à Windows).</summary>
    WindowsSonic,
    /// <summary>Virtualiseur tiers (Dolby Atmos pour casque, DTS Headphone:X) — généralement payant.</summary>
    ThirdPartyVirtualizer
}

/// <summary>Verdict sur le son spatial selon le périphérique et le mode.</summary>
public enum SpatialAudioVerdict
{
    /// <summary>Enceintes + stéréo : rien à faire (le son spatial casque ne concerne pas les enceintes).</summary>
    SpeakersStereoFine,
    /// <summary>Enceintes + virtualisation casque active : à désactiver (conçue pour un casque).</summary>
    SpeakersSpatialNotApplicable,
    /// <summary>Casque + stéréo : base neutre fiable ; Windows Sonic optionnel, à juger à l'oreille.</summary>
    HeadphonesStereoBaselineFine,
    /// <summary>Casque + son spatial actif : à garder si la localisation paraît meilleure, sinon A/B.</summary>
    HeadphonesSpatialTryByEar
}

/// <summary>Bilan du son spatial + conseil guidé.</summary>
public sealed record SpatialAudioAdvice(
    SpatialAudioVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le son spatial de Windows (Windows Sonic / Dolby Atmos pour casque / DTS
/// Headphone:X) selon le périphérique de sortie (casque ou enceintes) et le scénario (spec fiches
/// audio 71–75). Complément d'<see cref="AudioExclusiveModeAdvisor"/> et d'<see cref="AudioSampleRateAdvisor"/> :
/// ceux-ci portent sur le chemin audio et la fréquence d'échantillonnage ; celui-ci sur la virtualisation
/// spatiale.
///
/// <para><b>Honnêteté (fiche 00) :</b> le son spatial concerne la LOCALISATION et la PRÉFÉRENCE d'écoute,
/// jamais les FPS, et il n'« améliore pas la visée » — c'est une aide perceptive à juger à l'oreille, sans
/// gain garanti. Le stéréo est une base neutre parfaitement valable (beaucoup de joueurs compétitifs s'y
/// tiennent pour la constance). La virtualisation casque (Sonic/Atmos pour casque) est conçue pour un
/// CASQUE : l'activer sur des enceintes colore ou dégrade le rendu. Les virtualiseurs tiers sont souvent
/// PAYANTS, sans supériorité garantie sur le Sonic gratuit. L'application ne change pas le réglage : elle
/// oriente, de façon guidée et réversible, vers Paramètres → Système → Son → (périphérique) → Son spatial.
/// Les entrées sont toujours valides : pas d'état « inconnu ».</para>
/// </summary>
public static class SpatialAudioAdvisor
{
    private const string Guidance =
        " Réglage guidé : Paramètres → Système → Son → (périphérique de sortie) → Son spatial. " +
        "L'application ne modifie rien. Aucune promesse de FPS ni de meilleure visée.";

    public static SpatialAudioAdvice Advise(bool usingHeadphones, SpatialAudioMode mode, UsageScenario scenario)
    {
        bool competitive = scenario is UsageScenario.Competitive;

        if (!usingHeadphones)
        {
            if (mode == SpatialAudioMode.Off)
            {
                return new SpatialAudioAdvice(SpatialAudioVerdict.SpeakersStereoFine, false,
                    "Sortie sur enceintes, sans son spatial casque : rien à faire. La virtualisation « pour " +
                    "casque » ne concerne pas les enceintes." + Guidance);
            }

            return new SpatialAudioAdvice(SpatialAudioVerdict.SpeakersSpatialNotApplicable, true,
                "Sortie sur enceintes, mais une virtualisation casque (Windows Sonic / Atmos pour casque) est " +
                "active : elle est conçue pour un casque et, sur enceintes, colore ou dégrade le rendu. " +
                "Désactivez-la pour vos enceintes (le son spatial des enceintes passe par un autre réglage, " +
                "selon le matériel)." + Guidance);
        }

        // Casque
        if (mode == SpatialAudioMode.Off)
        {
            string note = competitive
                ? " En compétition, le stéréo offre une localisation constante et sans coloration ; vous pouvez " +
                  "essayer Windows Sonic (gratuit) pour un peu de verticalité, à condition qu'il vous paraisse " +
                  "plus lisible — pas par principe."
                : " Vous pouvez essayer Windows Sonic (gratuit) pour une scène plus enveloppante, à juger à " +
                  "l'oreille.";
            return new SpatialAudioAdvice(SpatialAudioVerdict.HeadphonesStereoBaselineFine, false,
                "Casque en stéréo : c'est une base neutre et fiable pour localiser les sons." + note +
                " Aucun réglage n'est imposé." + Guidance);
        }

        bool thirdParty = mode == SpatialAudioMode.ThirdPartyVirtualizer;
        string body = thirdParty
            ? "Un virtualiseur tiers (Dolby Atmos pour casque / DTS Headphone:X) est actif sur votre casque. " +
              "Ces solutions sont souvent payantes et n'offrent aucune supériorité garantie sur le Windows Sonic " +
              "gratuit : évaluez-le à l'oreille face au stéréo et au Sonic, et ne le gardez que s'il vous aide " +
              "vraiment à localiser."
            : "Windows Sonic pour casque est actif : gardez-le si la localisation (surtout la verticalité) vous " +
              "paraît meilleure, sinon comparez en A/B avec le stéréo et choisissez le plus lisible pour vous.";
        string scenarioNote = competitive
            ? " En compétition, la constance prime : tenez-vous-en au rendu que vous jugez le plus lisible, pas au " +
              "plus « impressionnant »."
            : "";
        return new SpatialAudioAdvice(SpatialAudioVerdict.HeadphonesSpatialTryByEar, false,
            body + scenarioNote + Guidance);
    }
}
