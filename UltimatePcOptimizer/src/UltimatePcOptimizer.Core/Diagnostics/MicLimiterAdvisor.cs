namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le limiteur du micro (plafond de sécurité contre l'écrêtage).</summary>
public enum MicLimiterVerdict
{
    /// <summary>Limiteur actif mais il écrase la parole normale (seuil trop bas) : remonter le plafond.</summary>
    RaiseCeilingLimiterTooLow,
    /// <summary>Limiteur actif mais des pics écrêtent encore : resserrer le plafond et baisser le gain en amont.</summary>
    TightenCeilingStillClipping,
    /// <summary>Limiteur bien réglé : n'intervient que sur les rares pics, parole intacte. À garder.</summary>
    LimiterWellSet,
    /// <summary>Pas de limiteur et des pics écrêtent : en envisager un comme filet de sécurité (dernier de la chaîne).</summary>
    ConsiderLimiterForPeaks,
    /// <summary>Pas de limiteur et aucun écrêtage : optionnel (simple filet), non indispensable si les niveaux sont maîtrisés.</summary>
    NoLimiterStrictlyNeeded
}

/// <summary>Bilan du limiteur du micro + conseil guidé.</summary>
public sealed record MicLimiterAdvice(
    MicLimiterVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le LIMITEUR du micro — d'après qu'un limiteur soit actif, que des pics forts ÉCRÊTENT
/// (saturent / distordent sur un cri, un éclat de rire) et qu'un limiteur actif ÉCRASE la parole normale (seuil
/// trop bas) — spec fiche 71 (capture/diffusion) + règle de vérité fiche 00.
///
/// <para>Position honnête : un limiteur pose un PLAFOND DUR — il empêche le signal de dépasser un seuil et
/// coupe net les pics soudains pour éviter l'écrêtage (la saturation numérique). C'est un FILET DE SÉCURITÉ,
/// dernier de la chaîne ; il ne rend PAS la voix plus forte ni plus propre. Réglé trop bas, il s'enclenche sur
/// la parole normale et la ternit / la distord ; posé juste sous 0 dB, il ne rattrape que le pic rare. Si rien
/// n'écrête, il reste optionnel.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est la protection contre la distorsion de la
/// voix, pas une question de performance. Distinct de <see cref="MicCompressorAdvisor"/> (qui réduit la
/// dynamique en continu), de <see cref="MicNoiseGateAdvisor"/> (qui coupe sous un seuil) et de
/// <see cref="MicNoiseSuppressionAdvisor"/> (qui retire le bruit) : le limiteur, lui, borne les PICS. Réglage
/// guidé (filtres audio d'OBS/Streamlabs), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class MicLimiterAdvisor
{
    private const string Guidance =
        " Réglage guidé (filtres audio d'OBS/Streamlabs), réversible ; l'application ne modifie rien. Il s'agit " +
        "de protéger la voix de la distorsion, pas de performance : aucune promesse de FPS.";

    public static MicLimiterAdvice Advise(
        bool limiterEnabled,
        bool peaksClipping,
        bool limiterSquashingNormalSpeech)
    {
        if (limiterEnabled)
        {
            if (limiterSquashingNormalSpeech)
            {
                return new MicLimiterAdvice(MicLimiterVerdict.RaiseCeilingLimiterTooLow, true,
                    "Le limiteur s'enclenche sur la parole normale (seuil trop bas) : il ternit et distord la " +
                    "voix en permanence. Remontez le plafond juste sous 0 dB pour qu'il ne rattrape que les rares " +
                    "pics ; si la voix est trop faible, corrigez plutôt le gain d'entrée, pas le limiteur." + Guidance);
            }

            return peaksClipping
                ? new MicLimiterAdvice(MicLimiterVerdict.TightenCeilingStillClipping, true,
                    "Le limiteur est actif mais des pics écrêtent encore : son plafond est trop haut ou le gain " +
                    "en amont est trop fort. Resserrez le plafond juste sous 0 dB et baissez le gain d'entrée / " +
                    "la sortie du compresseur pour que le limiteur fasse son office." + Guidance)
                : new MicLimiterAdvice(MicLimiterVerdict.LimiterWellSet, false,
                    "Limiteur bien réglé : il n'intervient que sur les rares pics et la parole reste intacte. À " +
                    "garder." + Guidance);
        }

        return peaksClipping
            ? new MicLimiterAdvice(MicLimiterVerdict.ConsiderLimiterForPeaks, true,
                "Pas de limiteur et des pics forts écrêtent (cri, éclat de rire) : un limiteur, posé comme filet " +
                "de sécurité juste sous 0 dB, coupe net ces pics et évite la saturation. À envisager en DERNIER " +
                "de la chaîne, après le compresseur." + Guidance)
            : new MicLimiterAdvice(MicLimiterVerdict.NoLimiterStrictlyNeeded, false,
                "Pas de limiteur et aucun écrêtage constaté : un limiteur reste un simple filet de sécurité, non " +
                "indispensable ici tant que les niveaux sont maîtrisés. Vous pouvez en poser un juste sous 0 dB " +
                "par précaution, sans urgence." + Guidance);
    }
}
