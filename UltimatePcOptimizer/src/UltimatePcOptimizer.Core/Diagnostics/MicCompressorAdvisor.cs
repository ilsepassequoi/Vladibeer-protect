namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le compresseur du micro (dynamique de la voix).</summary>
public enum MicCompressorVerdict
{
    /// <summary>Compresseur trop agressif (effet de pompage, fond remonté) : réduire le taux / le gain.</summary>
    EaseCompressionTooAggressive,
    /// <summary>Compresseur actif mais la voix reste inégale : augmenter légèrement la compression.</summary>
    IncreaseCompressionStillInconsistent,
    /// <summary>Compresseur bien réglé : voix régulière et naturelle. À garder.</summary>
    CompressorWellSet,
    /// <summary>Pas de compresseur et voix inégale : en envisager un pour une loudness constante.</summary>
    ConsiderCompressorForConsistency,
    /// <summary>Pas de compresseur et voix déjà régulière : inutile.</summary>
    NoCompressorNeeded
}

/// <summary>Bilan du compresseur du micro + conseil guidé.</summary>
public sealed record MicCompressorAdvice(
    MicCompressorVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le COMPRESSEUR du micro — d'après qu'un compresseur soit actif, que la voix soit
/// INÉGALE (volume qui varie fort, passe sous le son du jeu) et qu'un compresseur actif soit TROP agressif
/// (effet de « pompage », fond remonté) — spec fiche 71 (capture/diffusion) + règle de vérité fiche 00.
///
/// <para>Position honnête : un compresseur réduit la DYNAMIQUE de la voix — il baisse les pics forts puis
/// remonte l'ensemble (gain de compensation), pour une loudness plus CONSTANTE qui reste audible par-dessus le
/// jeu. Trop de compression sonne artificiel (« pompage ») et REMONTE le bruit de fond avec le reste : c'est
/// pourquoi la suppression de bruit et la porte de bruit viennent AVANT le compresseur dans la chaîne. Si la
/// voix est déjà régulière, un compresseur n'apporte rien.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est la CONSTANCE / le confort d'écoute de la
/// voix, pas une question de performance. Distinct de <see cref="MicNoiseGateAdvisor"/> (qui COUPE le micro sous
/// un seuil) et de <see cref="MicNoiseSuppressionAdvisor"/> (qui RETIRE le bruit pendant qu'on parle) : le
/// compresseur, lui, égalise le VOLUME. Réglage guidé (filtres audio d'OBS/Streamlabs), réversible ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class MicCompressorAdvisor
{
    private const string Guidance =
        " Réglage guidé (filtres audio d'OBS/Streamlabs), réversible ; l'application ne modifie rien. Il s'agit " +
        "de la constance et du confort d'écoute de la voix, pas de performance : aucune promesse de FPS.";

    public static MicCompressorAdvice Advise(
        bool compressorEnabled,
        bool loudnessInconsistent,
        bool overCompressedPumping)
    {
        if (compressorEnabled)
        {
            if (overCompressedPumping)
            {
                return new MicCompressorAdvice(MicCompressorVerdict.EaseCompressionTooAggressive, true,
                    "Le compresseur est trop agressif : la voix « pompe » (sonne artificielle) et le bruit de " +
                    "fond est remonté avec le reste. Réduisez le taux de compression et/ou le gain de " +
                    "compensation, et assurez-vous que la porte / la suppression de bruit agissent AVANT le " +
                    "compresseur dans la chaîne." + Guidance);
            }

            return loudnessInconsistent
                ? new MicCompressorAdvice(MicCompressorVerdict.IncreaseCompressionStillInconsistent, true,
                    "Compresseur actif mais la voix reste inégale (passe encore sous le son du jeu par moments) : " +
                    "augmentez légèrement la compression (seuil plus bas ou taux un peu plus élevé) sans aller " +
                    "jusqu'au pompage." + Guidance)
                : new MicCompressorAdvice(MicCompressorVerdict.CompressorWellSet, false,
                    "Compresseur bien réglé : la voix est régulière et naturelle, audible par-dessus le jeu. À " +
                    "garder." + Guidance);
        }

        return loudnessInconsistent
            ? new MicCompressorAdvice(MicCompressorVerdict.ConsiderCompressorForConsistency, true,
                "Pas de compresseur et une voix inégale (volume qui varie fort, qui passe sous le son du jeu) : " +
                "un compresseur égalise la loudness pour que la voix reste audible sans crier. À envisager, APRÈS " +
                "la porte / la suppression de bruit dans la chaîne." + Guidance)
            : new MicCompressorAdvice(MicCompressorVerdict.NoCompressorNeeded, false,
                "Pas de compresseur et une voix déjà régulière : un compresseur n'apporterait rien d'audible ici " +
                "et risquerait surtout de remonter le bruit de fond. Rien à ajouter." + Guidance);
    }
}
