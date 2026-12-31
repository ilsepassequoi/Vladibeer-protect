using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État de la résolution du minuteur système / horloge de plateforme.</summary>
public enum TimerResolutionVerdict
{
    /// <summary>Résolution au défaut (gérée par Windows) : sain.</summary>
    HealthyDefault,
    /// <summary>Résolution fine active, typiquement demandée par l'application de premier plan.</summary>
    FineTimerActive,
    /// <summary>Horloge de plateforme forcée (bcdedit useplatformclock) : réglage déconseillé.</summary>
    PlatformClockForced,
    /// <summary>Mesure indisponible ou invalide.</summary>
    Unknown
}

/// <summary>Bilan de la résolution du minuteur + conseil guidé.</summary>
public sealed record TimerResolutionAdvice(
    TimerResolutionVerdict Verdict,
    double CurrentResolutionMs,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la résolution du minuteur système et sur l'horloge de plateforme — un domaine
/// truffé de « tweaks » placebo ou néfastes (spec fiche 34, règle d'honnêteté fiche 00). L'honnêteté est
/// ici le cœur du sujet :
/// <list type="bullet">
/// <item>Forcer l'horloge de plateforme (bcdedit <c>useplatformclock=true</c>) impose souvent le HPET et
/// AUGMENTE la latence et la charge — Microsoft le déconseille ; l'advisor recommande de revenir au défaut.</item>
/// <item>Sous Windows 10 2004+ et Windows 11, la résolution du minuteur est gérée PAR PROCESSUS : un jeu
/// demande lui-même une résolution fine quand il tourne, donc la forcer globalement n'apporte quasi rien et
/// coûte en consommation et en pression DPC.</item>
/// </list>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucun gain de FPS n'est promis ; l'application ne modifie NI le BCD
/// NI la résolution du minuteur — tout est guidé et réversible. Mesure ≤ 0 ou non finie → inconnu.</para>
/// </summary>
public static class TimerResolutionAdvisor
{
    /// <summary>À cette valeur ou en dessous (ms), le minuteur est considéré « fin » (jeu au premier plan).</summary>
    public const double FineTimerAtOrBelowMs = 2.0;

    public static TimerResolutionAdvice Assess(
        double currentResolutionMs,
        bool platformClockForced,
        UsageScenario scenario)
    {
        if (currentResolutionMs <= 0
            || double.IsNaN(currentResolutionMs)
            || double.IsInfinity(currentResolutionMs))
        {
            return new TimerResolutionAdvice(TimerResolutionVerdict.Unknown, currentResolutionMs, false,
                "Résolution du minuteur indisponible ou invalide (attendue > 0 ms) : impossible de juger.");
        }

        // Un forçage de l'horloge de plateforme prime : c'est le seul vrai drapeau rouge à corriger.
        if (platformClockForced)
        {
            return new TimerResolutionAdvice(TimerResolutionVerdict.PlatformClockForced, currentResolutionMs, true,
                "L'horloge de plateforme est forcée (bcdedit useplatformclock=true). Microsoft déconseille ce " +
                "réglage : il impose souvent le HPET et AUGMENTE la latence et la charge au lieu de les réduire. " +
                "Recommandation : revenir au défaut (bcdedit /deletevalue useplatformclock) puis redémarrer. " +
                "Guidé — l'application ne modifie pas le BCD. Aucune promesse de FPS.");
        }

        bool fastPaced = scenario is UsageScenario.Competitive or UsageScenario.Mixed;
        string scenarioNote = fastPaced
            ? " Même en compétition, Windows privilégie déjà l'application au premier plan."
            : string.Empty;

        if (currentResolutionMs <= FineTimerAtOrBelowMs)
        {
            return new TimerResolutionAdvice(TimerResolutionVerdict.FineTimerActive, currentResolutionMs, false,
                $"Résolution du minuteur fine active (~{currentResolutionMs:0.##} ms), typiquement demandée par " +
                "l'application de premier plan (un jeu). C'est normal pendant le jeu. Sous Windows 10 2004+ et " +
                "Windows 11, cette résolution est gérée PAR PROCESSUS : inutile de la forcer globalement — le " +
                "forçage permanent n'apporte quasi rien et augmente la consommation et la pression DPC." +
                scenarioNote + " Aucune promesse de FPS.");
        }

        return new TimerResolutionAdvice(TimerResolutionVerdict.HealthyDefault, currentResolutionMs, false,
            $"Résolution du minuteur au défaut (~{currentResolutionMs:0.##} ms au repos). Sous Windows 10 2004+ " +
            "et Windows 11, un jeu demande lui-même une résolution fine quand il s'exécute ; rien à forcer " +
            "globalement. Les « tweaks » qui imposent 0,5 ms en permanence sont surtout un placebo et coûtent en " +
            "consommation." + scenarioNote + " Aucune promesse de FPS.");
    }
}
