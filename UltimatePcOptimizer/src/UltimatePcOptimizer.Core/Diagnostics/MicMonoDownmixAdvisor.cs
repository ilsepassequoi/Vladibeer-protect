namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la disposition des canaux du micro (mono vs stéréo).</summary>
public enum MicMonoDownmixVerdict
{
    /// <summary>Micro déjà en mono : voix centrée pour tous, aucune donnée gaspillée. Rien à changer.</summary>
    AlreadyMonoGood,
    /// <summary>Micro voix unique capté en stéréo : le passer en mono (centrage + moitié de données).</summary>
    DownmixToMono,
    /// <summary>Source réellement stéréo mais déséquilibrée : vérifier le routage/placement, pas un downmix.</summary>
    StereoImbalancedCheckRouting,
    /// <summary>Source réellement stéréo et équilibrée : garder la stéréo (un downmix écraserait l'image).</summary>
    StereoSourceKeep
}

/// <summary>Bilan de la disposition des canaux du micro + conseil guidé.</summary>
public sealed record MicMonoDownmixAdvice(
    MicMonoDownmixVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la DISPOSITION DES CANAUX du micro (mono vs stéréo) — d'après que le micro soit capté
/// en STÉRÉO, que la source soit RÉELLEMENT stéréo (instrument stéréo, deux entrées distinctes) plutôt qu'un
/// micro voix unique, et qu'un déséquilibre gauche/droite soit entendu — spec fiche 71 (capture/diffusion) +
/// règle de vérité fiche 00.
///
/// <para>Position honnête : un micro VOIX unique capté en stéréo ne porte aucune vraie information stéréo — les
/// deux canaux sont quasi identiques, et la voix peut « tirer » d'un côté sur certaines écoutes. Le passer en
/// mono (filtre « Downmix en mono » d'OBS, ou la case mono) CENTRE la voix pour tous les auditeurs (y compris
/// lecture mono / haut-parleur de téléphone) et divise par deux les données audio du micro. En revanche, une
/// source RÉELLEMENT stéréo (instrument, ambiance) perdrait son image à être réduite en mono : on ne downmixe
/// alors que si l'on n'a pas besoin de cette image.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est la CLARTÉ et la CONSTANCE de la voix pour
/// l'auditeur, pas une question de performance. Complémentaire des filtres de la chaîne micro
/// (<see cref="MicFilterChainReport"/>) et distinct du débit/fréquence audio
/// (<see cref="AudioSampleRateAdvisor"/>, <see cref="AudioBitDepthAdvisor"/>). Réglage guidé (propriétés audio
/// d'OBS/Streamlabs), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class MicMonoDownmixAdvisor
{
    private const string Guidance =
        " Réglage guidé (propriétés audio d'OBS/Streamlabs), réversible ; l'application ne modifie rien. Il " +
        "s'agit de la clarté et de la constance de la voix, pas de performance : aucune promesse de FPS.";

    public static MicMonoDownmixAdvice Advise(
        bool micCapturedInStereo,
        bool genuinelyStereoSource,
        bool voiceOffCenterOrImbalanced)
    {
        if (!micCapturedInStereo)
        {
            return new MicMonoDownmixAdvice(MicMonoDownmixVerdict.AlreadyMonoGood, false,
                "Le micro est déjà en mono : la voix est centrée pour tous les auditeurs (y compris en lecture " +
                "mono) et aucune donnée n'est gaspillée en double canal. Rien à changer." + Guidance);
        }

        if (!genuinelyStereoSource)
        {
            string symptom = voiceOffCenterOrImbalanced
                ? "La voix tire d'un côté et "
                : "";
            return new MicMonoDownmixAdvice(MicMonoDownmixVerdict.DownmixToMono, true,
                symptom + "le micro est un micro voix unique capté en stéréo : passez-le en mono (filtre " +
                "« Downmix en mono » d'OBS, ou la case mono de la source). Cela centre la voix pour tous les " +
                "auditeurs, évite qu'elle dérive à gauche/droite, et divise par deux les données audio du micro." + Guidance);
        }

        return voiceOffCenterOrImbalanced
            ? new MicMonoDownmixAdvice(MicMonoDownmixVerdict.StereoImbalancedCheckRouting, false,
                "La source est réellement stéréo mais déséquilibrée : c'est un problème de routage ou de " +
                "placement (gains gauche/droite, câblage), pas de downmix. Vérifiez les niveaux des deux canaux ; " +
                "ne passez en mono que si vous n'avez pas besoin de l'image stéréo." + Guidance)
            : new MicMonoDownmixAdvice(MicMonoDownmixVerdict.StereoSourceKeep, false,
                "La source est réellement stéréo et équilibrée : gardez la stéréo, un downmix en mono écraserait " +
                "son image. Rien à changer." + Guidance);
    }
}
