namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur un fond d'écran animé pendant le jeu.</summary>
public enum LiveWallpaperVerdict
{
    /// <summary>Aucun fond d'écran animé : rien à faire.</summary>
    NoLiveWallpaperNothingToDo,
    /// <summary>Animé mais se met en pause quand un jeu tourne, non visible sur un 2e écran : aucun coût.</summary>
    ActivePausesCorrectlyFine,
    /// <summary>Animé sans pause automatique : activer la pause quand une appli/plein écran tourne.</summary>
    ActiveNoPauseEnablePause,
    /// <summary>Animé, en pause sur l'écran focalisé mais visible sur un 2e écran : à connaître.</summary>
    ActiveVisibleOnSecondMonitorAware
}

/// <summary>Bilan de fond d'écran animé + conseil guidé.</summary>
public sealed record LiveWallpaperAdvice(
    LiveWallpaperVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le symptôme et la configuration, sur un FOND D'ÉCRAN ANIMÉ (Wallpaper
/// Engine, diaporama animé, fond vidéo) pendant le jeu, d'après sa présence, sa mise en pause automatique
/// quand un jeu tourne, et le fait qu'il reste visible sur un second écran pendant la partie (spec fiche 34 —
/// paramètres gaming + règle de vérité fiche 00).
///
/// <para>Position honnête (anti-placebo) :
/// <list type="bullet">
/// <item>La plupart de ces outils SE METTENT EN PAUSE automatiquement quand une application plein écran a le
/// focus (option souvent réglable) : en plein écran exclusif, il n'y a alors généralement aucun coût.</item>
/// <item>Le vrai cas gênant : la pause automatique est désactivée, ou le fond anime encore un SECOND écran
/// resté visible (fenêtré sans bordure).</item>
/// <item>Désactiver un fond animé n'est donc pas un gain universel : c'est piloté par la configuration et le
/// symptôme.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit d'un usage GPU/CPU de fond, pas de
/// la cadence de rendu. Le changement n'est suggéré que lorsque la pause automatique est absente. Distinct de
/// <see cref="WindowsVisualEffectsAdvisor"/> (animations et effets visuels de Windows) et de
/// <see cref="SecondaryMonitorAdvisor"/> (contenu lourd quelconque sur un 2e écran) : ici, précisément le
/// moteur de fond d'écran animé et son réglage de pause. Réglage guidé (option de l'outil, ou mettre en
/// pause) ; l'application ne modifie rien.</para>
/// </summary>
public static class LiveWallpaperAdvisor
{
    private const string Guidance =
        " Réglage guidé, réversible (option de l'outil ou mise en pause) ; l'application ne modifie rien. Il " +
        "s'agit d'un usage GPU/CPU de fond, pas de la cadence de rendu : aucune promesse de FPS.";

    public static LiveWallpaperAdvice Advise(
        bool liveWallpaperActive, bool pausesWhenGameRuns, bool visibleOnSecondMonitorWhilePlaying)
    {
        if (!liveWallpaperActive)
        {
            return new LiveWallpaperAdvice(LiveWallpaperVerdict.NoLiveWallpaperNothingToDo, false,
                "Aucun fond d'écran animé détecté : rien à faire." + Guidance);
        }

        if (!pausesWhenGameRuns)
        {
            return new LiveWallpaperAdvice(LiveWallpaperVerdict.ActiveNoPauseEnablePause, true,
                "Le fond d'écran animé continue de s'afficher pendant le jeu (pause automatique désactivée) : " +
                "activez l'option « mettre en pause quand une application / le plein écran est au premier plan » " +
                "de l'outil, ou mettez-le en pause, pour libérer le GPU/CPU de fond." + Guidance);
        }

        if (visibleOnSecondMonitorWhilePlaying)
        {
            return new LiveWallpaperAdvice(LiveWallpaperVerdict.ActiveVisibleOnSecondMonitorAware, false,
                "Le fond d'écran animé se met en pause sur l'écran focalisé, mais il continue d'animer un second " +
                "écran resté visible : si vous constatez une gêne, mettez-le en pause aussi sur le second écran " +
                "ou utilisez-y un fond statique ; sinon rien à changer." + Guidance);
        }

        return new LiveWallpaperAdvice(LiveWallpaperVerdict.ActivePausesCorrectlyFine, false,
            "Le fond d'écran animé se met en pause quand un jeu tourne et n'anime pas de second écran visible : " +
            "il n'a alors effectivement aucun coût pendant la partie. Rien à changer." + Guidance);
    }
}
