namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le mode d'activation du micro en communication (voix / appuyer-pour-parler).</summary>
public enum MicActivationModeVerdict
{
    /// <summary>Activation à la voix + risque de diffusion et touche disponible : envisager l'appuyer-pour-parler.</summary>
    ConsiderPushToTalkForPrivacy,
    /// <summary>Activation à la voix + risque de diffusion mais mains prises : resserrer le seuil + suppression de bruit.</summary>
    TightenVadThresholdHandsFull,
    /// <summary>Activation à la voix sans enjeu de diffusion : défaut mains libres correct. À garder.</summary>
    VoiceActivationFineHandsFree,
    /// <summary>Appuyer-pour-parler et une touche confortable existe : confidentialité garantie. À garder.</summary>
    PushToTalkPrivacyFine,
    /// <summary>Appuyer-pour-parler mais aucune touche confortable (mains prises) : envisager l'activation à la voix.</summary>
    PttAwkwardConsiderVad
}

/// <summary>Bilan du mode d'activation du micro + conseil guidé.</summary>
public sealed record MicActivationModeAdvice(
    MicActivationModeVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le MODE D'ACTIVATION du micro en COMMUNICATION (Discord / jeu : activation à la voix
/// vs appuyer-pour-parler) — d'après le mode actuel, un enjeu de confidentialité / bruit (stream, pièce
/// partagée, fond sonore) où une transmission accidentelle compte, et la disponibilité d'une touche confortable
/// à maintenir sans gêner le jeu — spec fiche 71 (capture/communication) + règle de vérité fiche 00.
///
/// <para>Position honnête, sans dogme : l'activation à la voix est MAINS LIBRES mais transmet TOUT ce qui passe
/// le seuil (fond sonore, conversation privée, bruits de clavier) ; l'appuyer-pour-parler GARANTIT qu'on ne
/// transmet qu'intentionnellement (confidentialité), mais exige une touche à maintenir — peu pratique quand les
/// deux mains sont sur les commandes, et il peut rogner le premier mot si l'on parle avant d'appuyer. Le bon
/// choix dépend de l'enjeu de diffusion ET de l'ergonomie, pas d'une règle unique.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est la confidentialité et la propreté des
/// communications, pas une question de performance. Ce « seuil de transmission » (côté voix-chat) est à
/// distinguer de la porte de bruit d'OBS (<see cref="MicNoiseGateAdvisor"/>, côté ce qui est ENREGISTRÉ) et se
/// marie bien avec la suppression de bruit (<see cref="MicNoiseSuppressionAdvisor"/>). Réglage guidé (paramètres
/// vocaux de Discord / du jeu), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class MicActivationModeAdvisor
{
    private const string Guidance =
        " Réglage guidé (paramètres vocaux de Discord / du jeu), réversible ; l'application ne modifie rien. Il " +
        "s'agit de la confidentialité et de la propreté des communications, pas de performance : aucune promesse de FPS.";

    public static MicActivationModeAdvice Advise(
        bool voiceActivated,
        bool privacyOrNoiseConcern,
        bool canSparePushToTalkKey)
    {
        if (voiceActivated)
        {
            if (privacyOrNoiseConcern)
            {
                return canSparePushToTalkKey
                    ? new MicActivationModeAdvice(MicActivationModeVerdict.ConsiderPushToTalkForPrivacy, true,
                        "En activation à la voix, tout ce qui passe le seuil est transmis : en stream ou en pièce " +
                        "partagée, cela risque de diffuser du bruit de fond ou une conversation privée. Comme une " +
                        "touche confortable est disponible, envisagez l'appuyer-pour-parler : vous ne transmettez " +
                        "qu'à dessein." + Guidance)
                    : new MicActivationModeAdvice(MicActivationModeVerdict.TightenVadThresholdHandsFull, true,
                        "En activation à la voix avec un enjeu de diffusion, mais sans touche confortable à " +
                        "maintenir (mains sur les commandes) : gardez l'activation à la voix mais RESSERREZ son " +
                        "seuil juste au-dessus du bruit de la pièce, et associez une suppression de bruit, pour ne " +
                        "pas transmettre le fond ni une parole non voulue." + Guidance);
            }

            return new MicActivationModeAdvice(MicActivationModeVerdict.VoiceActivationFineHandsFree, false,
                "Activation à la voix sans enjeu particulier de diffusion : c'est un défaut mains libres correct. " +
                "Gardez simplement un seuil sensé (juste au-dessus du bruit de fond) pour ne pas hacher la parole." + Guidance);
        }

        return canSparePushToTalkKey
            ? new MicActivationModeAdvice(MicActivationModeVerdict.PushToTalkPrivacyFine, false,
                "Appuyer-pour-parler avec une touche confortable : vous ne transmettez qu'intentionnellement, ce " +
                "qui garantit la confidentialité. À garder ; appuyez un court instant AVANT de parler pour ne pas " +
                "rogner le premier mot." + Guidance)
            : new MicActivationModeAdvice(MicActivationModeVerdict.PttAwkwardConsiderVad, true,
                "Appuyer-pour-parler mais aucune touche confortable à maintenir (les deux mains sont sur les " +
                "commandes) : cela rogne des mots ou casse la prise en main. Envisagez l'activation à la voix avec " +
                "un seuil resserré et une suppression de bruit, pour rester mains libres sans transmettre le fond." + Guidance);
    }
}
