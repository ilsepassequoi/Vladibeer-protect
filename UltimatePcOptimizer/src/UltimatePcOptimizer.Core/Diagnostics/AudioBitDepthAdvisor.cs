namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Profondeur de bits du format audio par défaut de Windows (Sound > Propriétés > Format).</summary>
public enum AudioBitDepth
{
    /// <summary>16 bits (format par défaut de la plupart des périphériques).</summary>
    SixteenBit,
    /// <summary>24 bits.</summary>
    TwentyFourBit,
    /// <summary>32 bits flottant.</summary>
    ThirtyTwoBitFloat,
    /// <summary>Profondeur inconnue / non lue.</summary>
    Unknown
}

/// <summary>Verdict sur la profondeur de bits audio.</summary>
public enum AudioBitDepthVerdict
{
    /// <summary>16 bits : parfait pour le jeu, rien à faire.</summary>
    SixteenFineForGaming,
    /// <summary>24/32 bits sans souci : inoffensif mais PAS plus rapide ni « meilleur pour le jeu ».</summary>
    HigherHarmlessNotFaster,
    /// <summary>24/32 bits avec craquements/coupures : essayer le format par défaut du périphérique.</summary>
    HigherWithGlitchesTryDefault,
    /// <summary>Profondeur inconnue : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de la profondeur de bits audio + conseil guidé.</summary>
public sealed record AudioBitDepthAdvice(
    AudioBitDepthVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur la PROFONDEUR DE BITS du format audio par défaut de
/// Windows (Son &gt; Propriétés du périphérique &gt; Avancé &gt; Format par défaut, p. ex. « 24 bits,
/// 48000 Hz ») — d'après la profondeur configurée et la présence de craquements/coupures audio observés
/// (spec fiches 73–74 — audio + règle de vérité fiche 00).
///
/// <para>Position honnête : la profondeur de bits (16 / 24 / 32 bits) ne change RIEN à la performance en jeu.
/// Passer en « 24 bits, 192000 Hz, qualité studio » en croyant « booster » le jeu est un placebo : la
/// différence audible avec 16 bits est nulle pour le son d'un jeu, et cela ne réduit aucune latence. 16 bits
/// est parfaitement adapté ; une profondeur supérieure est inoffensive mais pas « meilleure ». Le seul cas
/// actionnable est un SYMPTÔME : certains pilotes/applications se comportent mal sur un format NON par défaut
/// et produisent des craquements — revenir au format par défaut du périphérique lève le doute.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — la profondeur de bits est un choix de format,
/// pas un levier de performance ni de latence. Réglage guidé (panneau Son de Windows) et réversible ;
/// l'application oriente seulement. Distinct de <see cref="AudioSampleRateAdvisor"/> (fréquence
/// d'échantillonnage en Hz, l'autre moitié du même format).</para>
/// </summary>
public static class AudioBitDepthAdvisor
{
    private const string Guidance =
        " Réglage guidé (Son > Propriétés du périphérique > Avancé > Format par défaut) et réversible ; " +
        "l'application oriente seulement. La profondeur de bits est un choix de format, pas un levier de " +
        "performance : aucune promesse de FPS.";

    public static AudioBitDepthAdvice Advise(AudioBitDepth depth, bool cracklingOrGlitchesObserved)
    {
        switch (depth)
        {
            case AudioBitDepth.SixteenBit:
                return new AudioBitDepthAdvice(AudioBitDepthVerdict.SixteenFineForGaming, false,
                    "Format audio en 16 bits : c'est parfaitement adapté au jeu. La différence audible avec " +
                    "24 bits est nulle pour le son d'un jeu et ne change aucune latence. Rien à faire." +
                    Guidance);

            case AudioBitDepth.Unknown:
                return new AudioBitDepthAdvice(AudioBitDepthVerdict.UnknownCannotJudge, false,
                    "Profondeur de bits audio inconnue (non lue) : impossible de conseiller sans la valeur " +
                    "réelle." + Guidance);

            default: // TwentyFourBit / ThirtyTwoBitFloat
                return cracklingOrGlitchesObserved
                    ? new AudioBitDepthAdvice(AudioBitDepthVerdict.HigherWithGlitchesTryDefault, true,
                        "Format audio en 24/32 bits avec des craquements ou coupures observés : certains " +
                        "pilotes/applications se comportent mal sur un format non par défaut. Essayez le " +
                        "format par défaut du périphérique (souvent 16 bits) pour écarter une incompatibilité " +
                        "de format." + Guidance)
                    : new AudioBitDepthAdvice(AudioBitDepthVerdict.HigherHarmlessNotFaster, false,
                        "Format audio en 24/32 bits : c'est inoffensif, mais ce n'est NI plus rapide NI " +
                        "« meilleur pour le jeu ». La différence avec 16 bits est inaudible pour le son d'un " +
                        "jeu et ne change aucune latence — gardez-le si vous le souhaitez, ce n'est pas un " +
                        "réglage de performance." + Guidance);
        }
    }
}
