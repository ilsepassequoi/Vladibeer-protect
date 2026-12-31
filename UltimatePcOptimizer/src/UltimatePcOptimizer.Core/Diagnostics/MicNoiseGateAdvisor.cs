namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la porte de bruit (noise gate) du micro.</summary>
public enum MicNoiseGateVerdict
{
    /// <summary>Porte active mais trop agressive : elle coupe la parole douce / les fins de mots.</summary>
    LowerThresholdGateTooAggressive,
    /// <summary>Porte active mais le bruit de fond passe encore au repos : remonter légèrement le seuil.</summary>
    RaiseThresholdNoiseBleeds,
    /// <summary>Porte active et bien réglée : bruit coupé au repos, parole intacte. À garder.</summary>
    GateWellSet,
    /// <summary>Pas de porte mais bruit de fond audible entre les mots : en envisager une.</summary>
    ConsiderGateForBackgroundNoise,
    /// <summary>Pas de porte et environnement calme : inutile (une porte ne ferait que risquer de couper la voix).</summary>
    NoGateNeeded
}

/// <summary>Bilan de la porte de bruit du micro + conseil guidé.</summary>
public sealed record MicNoiseGateAdvice(
    MicNoiseGateVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la PORTE DE BRUIT (noise gate) du micro — d'après qu'une porte soit active, qu'un
/// bruit de fond reste audible ENTRE les mots (clavier, ventilateur, pièce) et qu'une porte active COUPE la
/// parole douce ou les fins de mots (seuil trop haut) — spec fiche 71 (capture/diffusion) + règle de vérité
/// fiche 00.
///
/// <para>Position honnête : une porte de bruit ne NETTOIE pas le son, elle COUPE le micro sous un seuil — elle
/// silence le fond quand vous ne parlez pas. Réglée trop haut, elle rogne la parole douce et les fins de mots ;
/// réglée trop bas, le bruit de fond passe quand même. La cible est un seuil JUSTE au-dessus du niveau de bruit
/// de la pièce, avec des temps d'attaque / maintien / relâchement pour ne pas hacher les mots. Dans un
/// environnement calme, une porte n'apporte rien et ne fait que risquer de couper la voix.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est la CLARTÉ de la voix pour l'auditeur, pas
/// une question de performance. Complémentaire et DISTINCTE de <see cref="MicNoiseSuppressionAdvisor"/> : la
/// suppression filtre le bruit PENDANT que vous parlez, la porte coupe le micro quand vous NE parlez PAS — deux
/// filtres différents de la chaîne micro. Réglage guidé (filtres audio d'OBS/Streamlabs), réversible ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class MicNoiseGateAdvisor
{
    private const string Guidance =
        " Réglage guidé (filtres audio d'OBS/Streamlabs), réversible ; l'application ne modifie rien. Il s'agit " +
        "de la clarté de la voix pour l'auditeur, pas de performance : aucune promesse de FPS.";

    public static MicNoiseGateAdvice Advise(
        bool gateEnabled,
        bool backgroundNoiseWhenIdle,
        bool gateClippingQuietSpeech)
    {
        if (gateEnabled)
        {
            if (gateClippingQuietSpeech)
            {
                return new MicNoiseGateAdvice(MicNoiseGateVerdict.LowerThresholdGateTooAggressive, true,
                    "La porte de bruit coupe la parole douce ou les fins de mots : son seuil est trop haut. " +
                    "Abaissez-le juste au-dessus du niveau de bruit de la pièce et allongez un peu le maintien / " +
                    "relâchement pour ne pas hacher les mots." + Guidance);
            }

            return backgroundNoiseWhenIdle
                ? new MicNoiseGateAdvice(MicNoiseGateVerdict.RaiseThresholdNoiseBleeds, true,
                    "La porte est active mais du bruit de fond passe encore quand vous ne parlez pas : remontez " +
                    "légèrement le seuil, juste au-dessus du niveau de bruit, sans aller jusqu'à rogner la parole " +
                    "douce." + Guidance)
                : new MicNoiseGateAdvice(MicNoiseGateVerdict.GateWellSet, false,
                    "Porte de bruit bien réglée : le fond est coupé au repos et la parole reste intacte. À " +
                    "garder." + Guidance);
        }

        return backgroundNoiseWhenIdle
            ? new MicNoiseGateAdvice(MicNoiseGateVerdict.ConsiderGateForBackgroundNoise, true,
                "Pas de porte de bruit et un bruit de fond (clavier, ventilateur, pièce) s'entend entre les " +
                "mots : une porte, avec un seuil juste au-dessus du niveau de bruit, le coupe quand vous ne " +
                "parlez pas. À envisager (la suppression de bruit, elle, agit pendant que vous parlez : les deux " +
                "sont complémentaires)." + Guidance)
            : new MicNoiseGateAdvice(MicNoiseGateVerdict.NoGateNeeded, false,
                "Pas de porte de bruit et environnement calme (aucun fond audible entre les mots) : une porte " +
                "n'apporterait rien ici et ne ferait que risquer de couper la voix. Rien à ajouter." + Guidance);
    }
}
