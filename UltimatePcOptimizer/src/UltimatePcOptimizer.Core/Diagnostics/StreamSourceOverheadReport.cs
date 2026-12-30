namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de charge des sources du logiciel de diffusion (surcharge CPU/GPU évitable).</summary>
public enum StreamSourceOverheadReadiness
{
    /// <summary>Aucune source à alléger : méthode de capture, webcam et sources navigateur bien réglées.</summary>
    NoSourceOverhead,
    /// <summary>Au moins une source peut être allégée sans rien perdre à l'écran.</summary>
    SourcesToTrim
}

/// <summary>Bilan composé de la charge des sources du logiciel de diffusion.</summary>
public sealed record StreamSourceOverheadAssessment(
    StreamSourceOverheadReadiness Readiness,
    int FlaggedSourceCount,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les trois leviers de COÛT des SOURCES du logiciel de diffusion — la MÉTHODE
/// DE CAPTURE (<see cref="StreamCaptureMethodAdvisor"/>), la SOURCE WEBCAM (<see cref="WebcamCaptureAdvisor"/>)
/// et les SOURCES NAVIGATEUR (<see cref="BrowserSourceAdvisor"/>) — en UN niveau de charge lisible + UNE étape
/// prioritaire, pour répondre à « ma diffusion surcharge le PC : quelle source alléger d'abord ? » (spec
/// fiches 76/78 — streaming + règle de vérité fiche 00).
///
/// <para>Chacun de ces leviers, quand il est signalé, représente une source qui coûte plus de CPU/GPU que
/// nécessaire sans rien apporter de visible aux spectateurs : capture d'écran là où une capture de jeu
/// suffirait, webcam capturée au-delà de sa taille d'affichage ou à 60 images/seconde sur un visage, source
/// navigateur plus rapide que le flux ou laissée active hors écran. L'ordre affiché est INDICATIF (du plus
/// structurel au plus ponctuel) ; l'étape mise en avant reprend MOT POUR MOT le conseil dominant déjà vérifié ;
/// le résumé n'énumère que des verdicts.</para>
///
/// <para>Complète <see cref="StreamHealthAdvisor"/> : celui-ci diagnostique OÙ est le goulot (réseau / encodage
/// / rendu) à partir des compteurs d'images, tandis que ce rapport agrège les RÉGLAGES DE SOURCE qui alourdissent
/// le rendu du logiciel de diffusion.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — alléger ces sources réduit la surcharge du
/// logiciel de diffusion, pas la cadence du jeu. Rejette les entrées nulles. Ce n'est pas un conseiller (hors
/// garde-fou de catalogue) mais il porte son propre test anti-promesse de FPS (sur l'étape ET le résumé).
/// L'application ne modifie rien et guide.</para>
/// </summary>
public static class StreamSourceOverheadReport
{
    public static StreamSourceOverheadAssessment Evaluate(
        StreamCaptureMethodAdvice capture,
        WebcamCaptureAdvice webcam,
        BrowserSourceAdvice browser)
    {
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(webcam);
        ArgumentNullException.ThrowIfNull(browser);

        int flagged =
            (capture.ChangeSuggested ? 1 : 0) +
            (webcam.ChangeSuggested ? 1 : 0) +
            (browser.ChangeSuggested ? 1 : 0);

        StreamSourceOverheadReadiness readiness =
            flagged > 0 ? StreamSourceOverheadReadiness.SourcesToTrim : StreamSourceOverheadReadiness.NoSourceOverhead;

        // Ordre d'urgence : méthode de capture (structurel) -> webcam -> sources navigateur.
        string step =
            capture.ChangeSuggested ? capture.Advice
            : webcam.ChangeSuggested ? webcam.Advice
            : browser.ChangeSuggested ? browser.Advice
            : "Aucune source à alléger : la méthode de capture, la webcam et les sources navigateur sont réglées " +
              "au plus juste pour ce que voient les spectateurs. Si la diffusion peine malgré tout, voyez " +
              "`StreamHealthAdvisor` pour situer le goulot (réseau / encodage / rendu). Réglages guidés " +
              "(propriétés des sources OBS/Streamlabs), réversibles ; l'application ne modifie rien.";

        return new StreamSourceOverheadAssessment(readiness, flagged, step, BuildSummary(capture, webcam, browser));
    }

    private static string BuildSummary(
        StreamCaptureMethodAdvice capture,
        WebcamCaptureAdvice webcam,
        BrowserSourceAdvice browser)
    {
        string capLabel = capture.Verdict == StreamCaptureMethodVerdict.UnknownCannotJudge ? "capture n/a"
            : capture.ChangeSuggested ? "capture a changer" : "capture ok";

        string webLabel = webcam.Verdict == WebcamCaptureVerdict.UnknownCannotJudge ? "webcam n/a"
            : webcam.ChangeSuggested ? "webcam a alleger" : "webcam ok";

        string brLabel = browser.Verdict == BrowserSourceVerdict.NoBrowserSources ? "navigateur n/a"
            : browser.ChangeSuggested ? "navigateur a alleger" : "navigateur ok";

        string priority =
            capture.ChangeSuggested ? "Priorite : corriger la methode de capture (levier le plus structurel)."
            : webcam.ChangeSuggested ? "Priorite : alleger la source webcam."
            : browser.ChangeSuggested ? "Priorite : alleger les sources navigateur."
            : "Charge des sources de diffusion coherente.";

        return $"Charge des sources de diffusion : {capLabel} \u00b7 {webLabel} \u00b7 {brLabel}. {priority} " +
               "Ordre indicatif : methode de capture \u2192 webcam \u2192 sources navigateur ; surcharge du " +
               "logiciel de diffusion (CPU/GPU), distincte du diagnostic de goulot (StreamHealthAdvisor).";
    }
}
