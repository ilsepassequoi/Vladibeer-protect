namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Mode de contrôle du débit de l'encodeur.</summary>
public enum RateControlMode
{
    /// <summary>Inconnu / non lu.</summary>
    Unknown,
    /// <summary>Débit constant (CBR).</summary>
    Cbr,
    /// <summary>Débit variable (VBR).</summary>
    Vbr,
    /// <summary>Quantisation constante (CQP/CRF).</summary>
    Cqp
}

/// <summary>Verdict sur le mode de contrôle du débit.</summary>
public enum StreamRateControlVerdict
{
    /// <summary>Mode non lu.</summary>
    Unknown,
    /// <summary>CBR en direct : le bon choix.</summary>
    CbrCorrectForLive,
    /// <summary>VBR/CQP en direct : basculer en CBR.</summary>
    NonCbrOnLiveSwitchToCbr,
    /// <summary>VBR/CQP en enregistrement local : bon choix.</summary>
    VariableGoodForRecording,
    /// <summary>CBR en enregistrement local : fonctionne, VBR/CQP meilleur par taille.</summary>
    CbrOnRecordingOptional
}

/// <summary>Bilan du contrôle du débit + conseil guidé.</summary>
public sealed record StreamRateControlAdvice(
    StreamRateControlVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le MODE DE CONTRÔLE DU DÉBIT de l'encodeur (CBR / VBR / CQP), d'après le mode courant
/// et la DESTINATION — diffusion en DIRECT vers une plateforme vs ENREGISTREMENT local (spec fiche 87/88 —
/// streaming + règle de vérité fiche 00). La recommandation S'INVERSE selon la destination.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>En DIRECT, le CBR (débit constant) est le bon choix : Twitch/YouTube attendent un débit stable, et il
/// évite les pics qui provoquent mise en mémoire tampon et images perdues côté spectateurs.</item>
/// <item>En ENREGISTREMENT local, le VBR ou le CQP/CRF donne une meilleure qualité par taille de fichier (le
/// débit monte sur les scènes complexes et descend sur les scènes simples).</item>
/// <item>Le CBR en enregistrement fonctionne mais gaspille de l'espace sur les scènes simples.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la stabilité du flux pour les
/// spectateurs (en direct) ou la qualité par taille de fichier (en enregistrement), pas la cadence du jeu du
/// streamer. Le changement n'est suggéré que pour un flux en direct qui n'est PAS en CBR. Distinct de
/// <see cref="StreamingBitrateAdvisor"/> (la VALEUR du débit), de <see cref="StreamKeyframeAdvisor"/>
/// (intervalle d'images-clés) et de <see cref="StreamOutputDownscaleAdvisor"/> (résolution de sortie). Réglage
/// guidé (sortie de l'encodeur, ex. OBS) ; l'application ne modifie rien.</para>
/// </summary>
public static class StreamRateControlAdvisor
{
    private const string Guidance =
        " Réglage guidé (paramètres de sortie de l'encodeur, ex. OBS) ; l'application ne modifie rien. Le sujet " +
        "est la stabilité du flux ou la taille de fichier, pas la cadence du jeu : aucune promesse de FPS.";

    public static StreamRateControlAdvice Advise(RateControlMode mode, bool liveStreaming)
    {
        if (mode == RateControlMode.Unknown)
        {
            return new StreamRateControlAdvice(StreamRateControlVerdict.Unknown, false,
                "Mode de contrôle du débit inconnu : impossible de conseiller sans la valeur." + Guidance);
        }

        if (liveStreaming)
        {
            if (mode == RateControlMode.Cbr)
            {
                return new StreamRateControlAdvice(StreamRateControlVerdict.CbrCorrectForLive, false,
                    "Diffusion en direct en CBR (débit constant) : c'est le bon choix. Les plateformes " +
                    "attendent un débit stable et le CBR évite les pics qui provoquent de la mise en mémoire " +
                    "tampon et des images perdues chez les spectateurs. Rien a changer." + Guidance);
            }

            return new StreamRateControlAdvice(StreamRateControlVerdict.NonCbrOnLiveSwitchToCbr, true,
                "Diffusion en direct en VBR/CQP : pour un flux en direct, basculez en CBR (débit constant). Le " +
                "VBR/CQP laisse le débit grimper sur les scènes complexes, ce que les plateformes gèrent mal " +
                "en direct (mise en mémoire tampon, images perdues côté spectateurs)." + Guidance);
        }

        // Enregistrement local
        if (mode == RateControlMode.Cbr)
        {
            return new StreamRateControlAdvice(StreamRateControlVerdict.CbrOnRecordingOptional, false,
                "Enregistrement local en CBR : cela fonctionne, mais le CBR gaspille de l'espace sur les " +
                "scènes simples. Pour une meilleure qualité par taille de fichier, le VBR ou le CQP/CRF est " +
                "préférable en local (optionnel)." + Guidance);
        }

        return new StreamRateControlAdvice(StreamRateControlVerdict.VariableGoodForRecording, false,
            "Enregistrement local en VBR/CQP : bon choix, meilleure qualité par taille de fichier (le débit " +
            "s'adapte à la complexité des scènes). Rien a changer." + Guidance);
    }
}
