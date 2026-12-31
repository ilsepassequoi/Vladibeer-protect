namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Méthode de capture utilisée par le logiciel de diffusion pour récupérer l'image du jeu.</summary>
public enum StreamCaptureMethod
{
    /// <summary>Capture de jeu (accroche le rendu du jeu) — la plus ciblée.</summary>
    GameCapture,
    /// <summary>Capture de fenêtre (une fenêtre précise).</summary>
    WindowCapture,
    /// <summary>Capture d'écran / moniteur (tout l'affichage) — la plus lourde.</summary>
    DisplayCapture,
    /// <summary>Méthode inconnue / non lue.</summary>
    Unknown
}

/// <summary>Verdict sur la méthode de capture du logiciel de diffusion.</summary>
public enum StreamCaptureMethodVerdict
{
    /// <summary>Capture de jeu pour un seul jeu : méthode efficace, à garder.</summary>
    GameCaptureEfficientKeep,
    /// <summary>Capture de jeu mais besoin de tout l'écran/plusieurs apps : elle n'attrape que le jeu accroché.</summary>
    GameCaptureMayMissOtherContent,
    /// <summary>Capture d'écran pour un seul jeu alors que l'accrochage fonctionne : passer en capture de jeu.</summary>
    SwitchToGameCaptureFromDisplay,
    /// <summary>Capture d'écran en repli car l'accrochage échoue : repli légitime, à garder.</summary>
    DisplayCaptureFallbackHookFails,
    /// <summary>Capture d'écran justifiée par un besoin de tout l'écran/plusieurs apps : bon outil.</summary>
    DisplayCaptureJustified,
    /// <summary>Capture de fenêtre sur un seul jeu alors que l'accrochage fonctionne : envisager la capture de jeu.</summary>
    ConsiderGameCaptureOverWindow,
    /// <summary>Capture de fenêtre comme choix/repli raisonnable.</summary>
    WindowCaptureReasonable,
    /// <summary>Méthode inconnue : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de la méthode de capture + conseil guidé.</summary>
public sealed record StreamCaptureMethodAdvice(
    StreamCaptureMethodVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la MÉTHODE DE CAPTURE du logiciel de diffusion (capture de jeu / de fenêtre /
/// d'écran) — d'après la méthode employée, le besoin réel de capturer TOUT l'écran ou PLUSIEURS applications,
/// et le fait que l'accrochage (hook) de la capture de jeu FONCTIONNE sur ce jeu (spec fiches 76/78 —
/// streaming + règle de vérité fiche 00).
///
/// <para>Position honnête : pour un seul jeu, la CAPTURE DE JEU accroche uniquement le rendu du jeu et reste
/// la méthode la plus ciblée (elle n'embarque pas le bureau ni les autres fenêtres). La CAPTURE D'ÉCRAN est la
/// plus lourde — elle capture tout l'affichage en continu et, sur certaines configurations portables à double
/// GPU, force une copie inter-GPU : elle ne se justifie que lorsqu'on a BESOIN de tout l'écran ou de plusieurs
/// applications. Quand l'accrochage de la capture de jeu ÉCHOUE (anti-triche, lanceur), la capture de fenêtre
/// ou d'écran est un repli LÉGITIME, pas une erreur.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de l'EFFICACITÉ de la capture (charge
/// CPU/GPU du logiciel de diffusion) et de la fiabilité, pas de la cadence du jeu. Un seul changement est
/// activement suggéré : abandonner la capture d'écran pour un seul jeu quand l'accrochage fonctionne. Complète
/// <see cref="StreamHealthAdvisor"/> (goulot de rendu) et <see cref="WebcamCaptureAdvisor"/> (source webcam).
/// Réglage guidé (propriétés de la source dans OBS/Streamlabs), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class StreamCaptureMethodAdvisor
{
    private const string Guidance =
        " Réglage guidé (type de source dans OBS/Streamlabs), réversible ; l'application ne modifie rien. Il " +
        "s'agit de l'efficacité et de la fiabilité de la capture, pas de la cadence du jeu : aucune promesse de FPS.";

    public static StreamCaptureMethodAdvice Advise(
        StreamCaptureMethod method,
        bool needsWholeScreenOrMultipleApps,
        bool gameCaptureHookWorks)
    {
        switch (method)
        {
            case StreamCaptureMethod.GameCapture:
                return needsWholeScreenOrMultipleApps
                    ? new StreamCaptureMethodAdvice(StreamCaptureMethodVerdict.GameCaptureMayMissOtherContent, false,
                        "Capture de jeu, mais vous avez besoin de tout l'écran ou de plusieurs applications : la " +
                        "capture de jeu n'attrape QUE le jeu accroché. Ajoutez une source adaptée (capture de " +
                        "fenêtre pour une app précise, capture d'écran si le bureau entier est nécessaire) plutôt " +
                        "que de tout basculer en capture d'écran." + Guidance)
                    : new StreamCaptureMethodAdvice(StreamCaptureMethodVerdict.GameCaptureEfficientKeep, false,
                        "Capture de jeu pour un seul jeu : méthode la plus ciblée (elle n'embarque ni le bureau " +
                        "ni les autres fenêtres). À garder." + Guidance);

            case StreamCaptureMethod.DisplayCapture:
                if (needsWholeScreenOrMultipleApps)
                {
                    return new StreamCaptureMethodAdvice(StreamCaptureMethodVerdict.DisplayCaptureJustified, false,
                        "Capture d'écran justifiée : vous avez besoin de tout l'affichage ou de plusieurs " +
                        "applications, c'est le bon outil. Gardez à l'esprit sa surcharge (elle capture tout en " +
                        "continu) et réservez-la à ce besoin." + Guidance);
                }
                return gameCaptureHookWorks
                    ? new StreamCaptureMethodAdvice(StreamCaptureMethodVerdict.SwitchToGameCaptureFromDisplay, true,
                        "Capture d'écran pour un seul jeu alors que l'accrochage de la capture de jeu fonctionne : " +
                        "c'est la méthode la plus lourde (elle capture tout l'affichage, bureau compris, et peut " +
                        "forcer une copie inter-GPU sur un portable). Passez en capture de jeu pour alléger la " +
                        "charge de capture." + Guidance)
                    : new StreamCaptureMethodAdvice(StreamCaptureMethodVerdict.DisplayCaptureFallbackHookFails, false,
                        "Capture d'écran en repli car l'accrochage de la capture de jeu échoue ici (anti-triche / " +
                        "lanceur) : repli légitime. Essayez aussi la capture de fenêtre ; sinon gardez la capture " +
                        "d'écran en acceptant sa surcharge." + Guidance);

            case StreamCaptureMethod.WindowCapture:
                return (!needsWholeScreenOrMultipleApps && gameCaptureHookWorks)
                    ? new StreamCaptureMethodAdvice(StreamCaptureMethodVerdict.ConsiderGameCaptureOverWindow, false,
                        "Capture de fenêtre sur un seul jeu alors que l'accrochage fonctionne : la capture de jeu " +
                        "est généralement plus efficace et plus fiable en plein écran. À envisager (optionnel ; la " +
                        "capture de fenêtre reste valable pour un jeu fenêtré/sans bordure)." + Guidance)
                    : new StreamCaptureMethodAdvice(StreamCaptureMethodVerdict.WindowCaptureReasonable, false,
                        "Capture de fenêtre comme choix ou repli raisonnable (jeu fenêtré, accrochage qui échoue, " +
                        "ou application précise à montrer). Pour un besoin de tout l'écran, une capture d'écran " +
                        "serait plus adaptée." + Guidance);

            default:
                return new StreamCaptureMethodAdvice(StreamCaptureMethodVerdict.UnknownCannotJudge, false,
                    "Méthode de capture inconnue (non lue) : impossible de conseiller sans savoir laquelle est " +
                    "employée et ce qui doit être capturé." + Guidance);
        }
    }
}
