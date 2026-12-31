namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Type d'encodeur vidéo utilisé pour la capture/diffusion.</summary>
public enum EncoderKind
{
    /// <summary>Logiciel (x264) : encode sur le CPU, partagé avec le jeu.</summary>
    Software,
    /// <summary>Matériel (NVENC / AMF / QSV) : puce d'encodage dédiée.</summary>
    Hardware
}

/// <summary>Vitesse du préréglage d'encodage (compromis coût d'encodage / qualité par débit).</summary>
public enum EncoderPresetSpeed
{
    /// <summary>Rapide (ex. x264 « veryfast », matériel P1-P2) : peu coûteux, qualité par débit moindre.</summary>
    Fast,
    /// <summary>Équilibré (ex. x264 « faster/fast », matériel P4) : compromis.</summary>
    Balanced,
    /// <summary>Lent (ex. x264 « slow/slower », matériel P6-P7) : meilleure qualité par débit, plus coûteux.</summary>
    Slow
}

/// <summary>Verdict sur le préréglage d'encodage.</summary>
public enum EncoderPresetVerdict
{
    /// <summary>Matériel, préréglage rapide : monter en qualité (la puce dédiée l'absorbe).</summary>
    HardwareRaisePresetQuality,
    /// <summary>Matériel, préréglage de qualité : bon choix.</summary>
    HardwareQualityPresetGood,
    /// <summary>Logiciel, CPU serré, préréglage déjà rapide : choix sûr.</summary>
    SoftwareFastSafeDefault,
    /// <summary>Logiciel, CPU serré, préréglage lourd : alléger (le jeu est affamé).</summary>
    SoftwareTooHeavyReduce,
    /// <summary>Logiciel, marge CPU, préréglage rapide : on peut viser un cran plus lent.</summary>
    SoftwareFastCanTryQuality,
    /// <summary>Logiciel, marge CPU, préréglage équilibré : raisonnable.</summary>
    SoftwareBalancedReasonable,
    /// <summary>Logiciel, marge CPU, préréglage lent : correct, mais attention aux pics de charge.</summary>
    SoftwareSlowOkWatchSpikes
}

/// <summary>Bilan du préréglage d'encodage + conseil guidé.</summary>
public sealed record EncoderPresetAdvice(
    EncoderPresetVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le PRÉRÉGLAGE D'ENCODAGE (la « vitesse » / « usage CPU » de l'encodeur : x264
/// veryfast…slower, ou P1…P7 côté matériel), d'après le type d'encodeur et la marge CPU (spec fiche 73 —
/// choix de l'encodeur + règle de vérité fiche 00). Le préréglage arbitre le COÛT d'encodage contre la QUALITÉ
/// par débit.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Encodeur LOGICIEL (x264) : il partage le CPU avec le jeu. Un préréglage plus lent donne une meilleure
/// qualité au même débit mais coûte plus de CPU ; trop lent avec un CPU serré, il affame le jeu et des images
/// encodées sont abandonnées. Visez le préréglage le plus lent que votre marge CPU autorise sans gêner le
/// jeu.</item>
/// <item>Encodeur MATÉRIEL (NVENC/AMF/QSV) : il décharge le travail sur une puce dédiée, donc un préréglage de
/// qualité ne coûte presque rien au jeu — autant monter en qualité.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la qualité d'encodage vs le coût
/// d'encodage, pas la cadence du jeu. Le changement n'est suggéré que là où le préréglage est clairement
/// mal adapté (matériel sous-exploité, ou logiciel trop lourd pour un CPU serré). Distinct du CHOIX
/// matériel/x264, du contrôle de débit (CBR/VBR) et du débit lui-même. Réglage guidé (logiciel de
/// capture/diffusion) ; l'application ne modifie rien.</para>
/// </summary>
public static class EncoderPresetAdvisor
{
    private const string Guidance =
        " Réglage guidé (logiciel de capture/diffusion), réversible ; l'application ne modifie rien. Le sujet " +
        "est la qualité d'encodage vs son coût, pas la cadence du jeu : aucune promesse de FPS.";

    public static EncoderPresetAdvice Advise(EncoderKind kind, EncoderPresetSpeed preset, bool cpuHeadroomTight)
    {
        if (kind == EncoderKind.Hardware)
        {
            if (preset == EncoderPresetSpeed.Fast)
            {
                return new EncoderPresetAdvice(EncoderPresetVerdict.HardwareRaisePresetQuality, true,
                    "Encodeur matériel avec un préréglage rapide : la puce d'encodage dédiée absorbe un " +
                    "préréglage de meilleure qualité presque sans coût pour le jeu. Montez en qualité (ex. P5-P7 " +
                    "selon le GPU)." + Guidance);
            }

            return new EncoderPresetAdvice(EncoderPresetVerdict.HardwareQualityPresetGood, false,
                "Encodeur matériel sur un préréglage de qualité : bon choix, la puce dédiée l'absorbe sans " +
                "peser sur le jeu. Rien a changer." + Guidance);
        }

        // Logiciel (x264)
        if (cpuHeadroomTight)
        {
            if (preset == EncoderPresetSpeed.Fast)
            {
                return new EncoderPresetAdvice(EncoderPresetVerdict.SoftwareFastSafeDefault, false,
                    "Encodeur logiciel (x264) avec un CPU serré et un préréglage déjà rapide : c'est le choix " +
                    "sûr, il ménage le CPU partagé avec le jeu. Rien a changer tant que la marge reste faible." +
                    Guidance);
            }

            return new EncoderPresetAdvice(EncoderPresetVerdict.SoftwareTooHeavyReduce, true,
                "Encodeur logiciel (x264) avec un CPU serré et un préréglage lourd : il affame le jeu et des " +
                "images encodées risquent d'être abandonnées. Passez à un préréglage plus rapide (ex. veryfast) " +
                "ou basculez sur l'encodeur matériel si disponible." + Guidance);
        }

        // Logiciel avec marge CPU
        if (preset == EncoderPresetSpeed.Fast)
        {
            return new EncoderPresetAdvice(EncoderPresetVerdict.SoftwareFastCanTryQuality, false,
                "Encodeur logiciel (x264) avec de la marge CPU et un préréglage rapide : correct. Si la marge " +
                "le permet, vous pouvez viser un cran plus lent pour une meilleure qualité au même débit." +
                Guidance);
        }

        if (preset == EncoderPresetSpeed.Balanced)
        {
            return new EncoderPresetAdvice(EncoderPresetVerdict.SoftwareBalancedReasonable, false,
                "Encodeur logiciel (x264) sur un préréglage équilibré avec de la marge CPU : compromis " +
                "raisonnable entre qualité et coût. Rien a changer." + Guidance);
        }

        return new EncoderPresetAdvice(EncoderPresetVerdict.SoftwareSlowOkWatchSpikes, false,
            "Encodeur logiciel (x264) sur un préréglage lent avec de la marge CPU : qualité au rendez-vous, " +
            "mais surveillez les pics de charge du jeu — un à-coup peut faire abandonner des images encodées. " +
            "Reculez d'un cran si cela arrive." + Guidance);
    }
}
