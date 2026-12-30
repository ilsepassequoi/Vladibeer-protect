namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le rendu de l'aperçu du logiciel de diffusion (coût GPU évitable).</summary>
public enum StreamPreviewRenderVerdict
{
    /// <summary>GPU saturé et aperçu non nécessaire : désactiver l'aperçu pour rendre du GPU au jeu/encodeur.</summary>
    DisablePreviewToFreeGpu,
    /// <summary>GPU saturé, aperçu nécessaire, mais le mode Studio rend la scène deux fois : le couper d'abord.</summary>
    DisableStudioModeKeepPreview,
    /// <summary>GPU saturé, aperçu unique nécessaire et mode Studio déjà coupé : le coût de l'aperçu est minime, chercher ailleurs.</summary>
    PreviewNeededLookElsewhere,
    /// <summary>GPU avec marge et mode Studio actif : le double rendu est abordable. À garder si utile.</summary>
    StudioModeFineWithHeadroom,
    /// <summary>GPU avec marge, aperçu simple : son coût de rendu est négligeable. Rien à changer.</summary>
    PreviewFineNoChange
}

/// <summary>Bilan du rendu de l'aperçu du logiciel de diffusion + conseil guidé.</summary>
public sealed record StreamPreviewRenderAdvice(
    StreamPreviewRenderVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le RENDU DE L'APERÇU du logiciel de diffusion (OBS/Streamlabs) — d'après que le GPU
/// soit SATURÉ au rendu (lag de rendu signalé), que le MODE STUDIO soit actif (il rend la scène DEUX fois :
/// aperçu + programme) et que l'utilisateur puisse SE PASSER de regarder l'aperçu (second écran, confiance dans
/// la composition) — spec fiches 76/78 (streaming) + règle de vérité fiche 00.
///
/// <para>Position honnête : afficher l'aperçu de la scène COÛTE du GPU, et le mode Studio le double. Quand le
/// GPU est le GOULOT au rendu, désactiver l'aperçu (clic droit → « Désactiver l'aperçu ») ou couper le mode
/// Studio rend ce GPU au jeu et à l'encodeur. Mais ce n'est utile QUE si le GPU est réellement la contrainte :
/// avec de la marge, le gain est nul, et l'économie reste modeste même quand elle aide. Désactiver l'aperçu
/// signifie ne plus voir sa composition d'un coup d'œil — acceptable avec un second écran, pas si l'on compte
/// dessus.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — cela ne libère du GPU que lorsque le rendu de
/// l'aperçu est la contrainte, et modestement. Complète <see cref="StreamHealthAdvisor"/> qui, lui, SITUE le
/// goulot (réseau / encodage / rendu) : ce conseil est le geste à poser quand le rendu est limité par le GPU.
/// Réglage guidé (fenêtre d'OBS/Streamlabs), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class StreamPreviewRenderAdvisor
{
    private const string Guidance =
        " Réglage guidé (fenêtre d'OBS/Streamlabs), réversible ; l'application ne modifie rien. Cela ne libère du " +
        "GPU que si le rendu de l'aperçu est la contrainte, et modestement : aucune promesse de FPS.";

    public static StreamPreviewRenderAdvice Advise(
        bool gpuRenderTight,
        bool studioModeOn,
        bool canForgoPreview)
    {
        if (gpuRenderTight)
        {
            if (canForgoPreview)
            {
                return new StreamPreviewRenderAdvice(StreamPreviewRenderVerdict.DisablePreviewToFreeGpu, true,
                    "Le GPU est saturé au rendu et vous n'avez pas besoin de regarder l'aperçu : désactivez-le " +
                    "(clic droit sur l'aperçu → « Désactiver l'aperçu ») pour rendre ce GPU au jeu et à " +
                    "l'encodeur. Vous pourrez le réafficher à tout moment." + Guidance);
            }

            return studioModeOn
                ? new StreamPreviewRenderAdvice(StreamPreviewRenderVerdict.DisableStudioModeKeepPreview, true,
                    "Le GPU est saturé au rendu et vous avez besoin de l'aperçu, mais le mode Studio rend la scène " +
                    "DEUX fois (aperçu + programme) : coupez d'abord le mode Studio, vous gardez un aperçu unique " +
                    "pour un coût de rendu réduit de moitié." + Guidance)
                : new StreamPreviewRenderAdvice(StreamPreviewRenderVerdict.PreviewNeededLookElsewhere, false,
                    "Le GPU est saturé au rendu mais vous avez besoin de l'aperçu unique, et le mode Studio est " +
                    "déjà coupé : le coût de rendu de l'aperçu est ici minime. Cherchez le GPU ailleurs " +
                    "(résolution de sortie, préréglage de l'encodeur, effets de scène) — voyez `StreamHealthAdvisor`." + Guidance);
        }

        return studioModeOn
            ? new StreamPreviewRenderAdvice(StreamPreviewRenderVerdict.StudioModeFineWithHeadroom, false,
                "Le GPU a de la marge au rendu : le double rendu du mode Studio (aperçu + programme) est " +
                "abordable. À garder si la transition par le mode Studio vous est utile." + Guidance)
            : new StreamPreviewRenderAdvice(StreamPreviewRenderVerdict.PreviewFineNoChange, false,
                "Le GPU a de la marge au rendu : le coût d'affichage de l'aperçu est négligeable. Rien à changer ; " +
                "désactiver l'aperçu n'apporterait rien de perceptible ici." + Guidance);
    }
}
