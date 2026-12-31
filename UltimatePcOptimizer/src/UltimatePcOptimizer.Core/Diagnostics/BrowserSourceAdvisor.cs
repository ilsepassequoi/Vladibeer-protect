namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les sources navigateur (alertes / superpositions) du logiciel de diffusion.</summary>
public enum BrowserSourceVerdict
{
    /// <summary>Aucune source navigateur : rien à régler ici.</summary>
    NoBrowserSources,
    /// <summary>Une source navigateur tourne au-dessus de la cadence du flux : plafonner sa cadence.</summary>
    CapBrowserFpsToStream,
    /// <summary>Des sources non visibles restent actives : activer « arrêter quand masqué ».</summary>
    EnableShutdownWhenHidden,
    /// <summary>Sources navigateur bien configurées : rien à changer.</summary>
    WellConfiguredKeep
}

/// <summary>Bilan des sources navigateur + conseil guidé.</summary>
public sealed record BrowserSourceAdvice(
    BrowserSourceVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur les SOURCES NAVIGATEUR du logiciel de diffusion (boîtes d'alertes, superpositions de
/// chat, widgets) — d'après la présence de telles sources, le fait qu'au moins une rende AU-DESSUS de la
/// cadence du flux, et le fait que des sources NON visibles restent actives (option « arrêter la source quand
/// elle n'est pas visible » désactivée) — spec fiches 76/78 (streaming) + règle de vérité fiche 00.
///
/// <para>Position honnête : chaque source navigateur fait tourner une instance complète de Chromium (CPU, GPU,
/// mémoire). Deux réglages simples et honnêtes allègent la charge du logiciel de diffusion sans rien perdre à
/// l'écran : plafonner la cadence de la source à celle du flux (une boîte d'alertes à 60 images/seconde quand
/// on diffuse à 30 est du gaspillage), et activer « arrêter quand masqué » pour les sources qui ne sont pas
/// affichées en permanence.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de la surcharge du logiciel de
/// diffusion (CPU/GPU/mémoire), pas de la cadence du jeu. Complète <see cref="StreamCaptureMethodAdvisor"/>
/// (méthode de capture), <see cref="WebcamCaptureAdvisor"/> (source webcam) et <see cref="StreamHealthAdvisor"/>
/// (goulot de rendu). Réglage guidé (propriétés de la source dans OBS/Streamlabs), réversible ; l'application
/// ne modifie rien.</para>
/// </summary>
public static class BrowserSourceAdvisor
{
    private const string Guidance =
        " Réglage guidé (propriétés de la source dans OBS/Streamlabs), réversible ; l'application ne modifie " +
        "rien. Il s'agit de la surcharge du logiciel de diffusion (CPU/GPU/mémoire), pas de la cadence du jeu : " +
        "aucune promesse de FPS.";

    public static BrowserSourceAdvice Advise(
        bool hasBrowserSources,
        bool highFpsBrowserSources,
        bool inactiveSourcesKeptRunning)
    {
        if (!hasBrowserSources)
        {
            return new BrowserSourceAdvice(BrowserSourceVerdict.NoBrowserSources, false,
                "Aucune source navigateur (alertes, chat, widgets) détectée : rien à régler ici." + Guidance);
        }

        if (highFpsBrowserSources)
        {
            return new BrowserSourceAdvice(BrowserSourceVerdict.CapBrowserFpsToStream, true,
                "Au moins une source navigateur (alerte / superposition) rend au-dessus de la cadence du flux : " +
                "une boîte d'alertes à 60 images/seconde quand vous diffusez à 30 fait tourner un Chromium plus " +
                "vite que nécessaire pour rien. Plafonnez la cadence de la source (FPS personnalisé) sur celle du " +
                "flux." + Guidance);
        }

        if (inactiveSourcesKeptRunning)
        {
            return new BrowserSourceAdvice(BrowserSourceVerdict.EnableShutdownWhenHidden, true,
                "Des sources navigateur non affichées en permanence restent actives : chacune garde un Chromium " +
                "complet en mémoire même hors écran. Activez « arrêter la source quand elle n'est pas visible » " +
                "(et « actualiser quand active ») pour libérer CPU/GPU/mémoire quand elles sont masquées." +
                Guidance);
        }

        return new BrowserSourceAdvice(BrowserSourceVerdict.WellConfiguredKeep, false,
            "Sources navigateur bien configurées (cadence alignée sur le flux, arrêt quand masquées) : rien à " +
            "changer." + Guidance);
    }
}
