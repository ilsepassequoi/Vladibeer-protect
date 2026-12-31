namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la façon dont le joueur regarde une source capturée (carte de capture).</summary>
public enum CaptureCardPassthroughVerdict
{
    /// <summary>Pas de carte de capture dans la configuration : ne s'applique pas.</summary>
    NoCaptureCardNotApplicable,
    /// <summary>Joue sur l'aperçu logiciel alors qu'un passthrough/affichage direct existe : y basculer.</summary>
    UsePassthroughNotPreview,
    /// <summary>Joue sur l'aperçu, pas de passthrough : réduire la latence de l'aperçu (vrai correctif = matériel).</summary>
    ReducePreviewLatencyNoPassthrough,
    /// <summary>Joue déjà sur un affichage direct / passthrough : bonne configuration. À garder.</summary>
    PlayingOffDirectGood
}

/// <summary>Bilan de la voie d'affichage d'une source capturée + conseil guidé.</summary>
public sealed record CaptureCardPassthroughAdvice(
    CaptureCardPassthroughVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la VOIE D'AFFICHAGE d'une source capturée via une CARTE DE CAPTURE (console ou second
/// PC de jeu capturé vers le PC de diffusion) — d'après qu'une carte de capture soit utilisée, que le joueur
/// réagisse à l'APERÇU LOGICIEL de capture plutôt qu'à un affichage direct, et qu'un PASSTHROUGH HDMI (ou un
/// écran branché directement sur la source) soit disponible — spec fiches 76/78 (streaming) + règle de vérité
/// fiche 00.
///
/// <para>Position honnête : jouer en regardant l'aperçu du logiciel de capture AJOUTE de la latence (capture +
/// décodage + affichage) entre l'action et ce que voit le joueur — gênant en jeu réactif. La bonne pratique est
/// de jouer sur le PASSTHROUGH de la carte (ou un écran branché directement sur la source) et de ne garder
/// l'aperçu que pour surveiller le rendu du stream. Sans passthrough ni écran direct, cette latence est
/// inhérente au matériel : on peut la réduire (mode d'aperçu à plus faible latence) mais le vrai correctif est
/// une carte AVEC passthrough.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de la LATENCE D'ENTRÉE ressentie par
/// le joueur d'une source capturée, pas de la cadence du jeu. Ne s'applique pas sans carte de capture : on le
/// dit. Distinct de <see cref="StreamCaptureMethodAdvisor"/> (méthode de capture VIDÉO pour le flux) et de
/// <see cref="LocalLatencyChainReport"/> (chaîne locale souris→écran). Réglage guidé (câblage / paramètres du
/// logiciel de capture), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class CaptureCardPassthroughAdvisor
{
    private const string Guidance =
        " Réglage guidé (câblage / paramètres du logiciel de capture), réversible ; l'application ne modifie rien. " +
        "Il s'agit de la latence d'entrée du joueur d'une source capturée, pas de la cadence du jeu : aucune " +
        "promesse de FPS.";

    public static CaptureCardPassthroughAdvice Advise(
        bool usingCaptureCard,
        bool playingOffSoftwarePreview,
        bool passthroughOrDirectDisplayAvailable)
    {
        if (!usingCaptureCard)
        {
            return new CaptureCardPassthroughAdvice(CaptureCardPassthroughVerdict.NoCaptureCardNotApplicable, false,
                "Aucune carte de capture dans votre configuration : ce conseil ne s'applique pas." + Guidance);
        }

        if (!playingOffSoftwarePreview)
        {
            return new CaptureCardPassthroughAdvice(CaptureCardPassthroughVerdict.PlayingOffDirectGood, false,
                "Vous jouez déjà sur un affichage direct / passthrough plutôt que sur l'aperçu logiciel de " +
                "capture : c'est la bonne configuration (latence d'entrée minimale). Gardez l'aperçu uniquement " +
                "pour surveiller le rendu du stream." + Guidance);
        }

        return passthroughOrDirectDisplayAvailable
            ? new CaptureCardPassthroughAdvice(CaptureCardPassthroughVerdict.UsePassthroughNotPreview, true,
                "Vous jouez sur l'aperçu du logiciel de capture, ce qui ajoute de la latence (capture + décodage " +
                "+ affichage) : basculez sur le passthrough HDMI de la carte (ou un écran branché directement sur " +
                "la source) pour jouer, et ne gardez l'aperçu que pour surveiller le stream." + Guidance)
            : new CaptureCardPassthroughAdvice(CaptureCardPassthroughVerdict.ReducePreviewLatencyNoPassthrough, true,
                "Vous jouez sur l'aperçu et aucun passthrough ni écran direct n'est disponible : cette latence est " +
                "inhérente à ce matériel. Réduisez-la en réglant le logiciel de capture sur son mode d'aperçu à " +
                "plus faible latence ; le vrai correctif reste une carte AVEC passthrough." + Guidance);
    }
}
