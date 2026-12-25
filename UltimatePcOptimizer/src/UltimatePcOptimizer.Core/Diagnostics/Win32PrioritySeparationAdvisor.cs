namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la valeur de registre Win32PrioritySeparation (boost de premier plan / quantum).</summary>
public enum Win32PrioritySeparationVerdict
{
    /// <summary>Valeur « Programmes » (0x26 = 38) : défaut bureau/jeu, déjà idéale.</summary>
    ProgramsDefaultHealthy,
    /// <summary>Valeur « Services d'arrière-plan » (0x18 = 24) : oriente serveur, défavorise le premier plan.</summary>
    BackgroundServices,
    /// <summary>Autre valeur « gaming » exotique : placebo sans gain fiable, revenir au défaut.</summary>
    ExoticValuePlacebo,
    /// <summary>Valeur hors de la plage attendue : inhabituelle, revenir au défaut.</summary>
    OutOfRange
}

/// <summary>Bilan de Win32PrioritySeparation + conseil guidé.</summary>
public sealed record Win32PrioritySeparationAdvice(
    Win32PrioritySeparationVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon anti-placebo, sur la valeur de registre <c>Win32PrioritySeparation</c>
/// (HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl) — celle que pilote le choix « Ajuster pour
/// obtenir les meilleures performances : les programmes / les services d'arrière-plan » (spec fiche 00 —
/// anti-placebo, thème CPU/planification). Elle règle le boost de priorité du processus au premier plan,
/// la longueur du quantum (court/long) et son caractère variable/fixe.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>« Les programmes » (0x26 = 38) est DÉJÀ le défaut des éditions bureau de Windows : boost de premier
/// plan + quantum court et variable, idéal pour l'interactif et le jeu. Rien à changer.</item>
/// <item>« Les services d'arrière-plan » (0x18 = 24) est l'orientation serveur (quantum long/fixe, pas de
/// boost de premier plan) : sur un PC de jeu, revenir à « Les programmes ».</item>
/// <item>Les valeurs hexadécimales « gaming » exotiques issues de guides (autres que 0x26) n'apportent AUCUN
/// gain fiable et peuvent déséquilibrer l'ordonnancement : revenir au défaut.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; jamais poussé « pour la perf ». Distinct de
/// <see cref="ProcessPriorityAdvisor"/> (priorité d'UN processus) et de <see cref="MmcssResponsivenessAdvisor"/>
/// (réserve MMCSS). Le changement n'est suggéré que lorsque la valeur n'est pas déjà « Les programmes ».
/// Réglage registre (administrateur, réversible — sauvegarde de l'octet) ou interface guidée (Options de
/// performances) ; l'application ne modifie rien ici, elle oriente. Valeur entière toujours acceptée.</para>
/// </summary>
public static class Win32PrioritySeparationAdvisor
{
    /// <summary>Valeur « Les programmes » (défaut bureau/jeu).</summary>
    public const int ProgramsValue = 0x26; // 38
    /// <summary>Valeur « Les services d'arrière-plan » (orientation serveur).</summary>
    public const int BackgroundServicesValue = 0x18; // 24
    /// <summary>Borne basse de la plage attendue (octet 6 bits).</summary>
    public const int MinValue = 0;
    /// <summary>Borne haute de la plage attendue (octet 6 bits).</summary>
    public const int MaxValue = 63;

    private const string Guidance =
        " Réglage via les Options de performances de Windows (« Ajuster pour obtenir les meilleures " +
        "performances : les programmes ») ou le registre (administrateur, réversible) ; l'application ne " +
        "modifie rien. Aucune promesse de FPS.";

    public static Win32PrioritySeparationAdvice Advise(int win32PrioritySeparation)
    {
        if (win32PrioritySeparation < MinValue || win32PrioritySeparation > MaxValue)
        {
            return new Win32PrioritySeparationAdvice(Win32PrioritySeparationVerdict.OutOfRange, true,
                $"La valeur Win32PrioritySeparation ({win32PrioritySeparation}) sort de la plage attendue " +
                $"(0 à {MaxValue}). C'est inhabituel : revenez au défaut « Les programmes » (0x26 = 38)." +
                Guidance);
        }

        if (win32PrioritySeparation == ProgramsValue)
        {
            return new Win32PrioritySeparationAdvice(Win32PrioritySeparationVerdict.ProgramsDefaultHealthy, false,
                "Win32PrioritySeparation est sur « Les programmes » (0x26 = 38), le défaut des éditions bureau " +
                "de Windows : boost de premier plan + quantum court et variable, idéal pour le jeu. Rien à " +
                "changer." + Guidance);
        }

        if (win32PrioritySeparation == BackgroundServicesValue)
        {
            return new Win32PrioritySeparationAdvice(Win32PrioritySeparationVerdict.BackgroundServices, true,
                "Win32PrioritySeparation est sur « Les services d'arrière-plan » (0x18 = 24), l'orientation " +
                "serveur (quantum long/fixe, pas de boost de premier plan). Sur un PC de jeu, revenez à " +
                "« Les programmes » (0x26 = 38) pour que le jeu au premier plan soit favorisé." + Guidance);
        }

        return new Win32PrioritySeparationAdvice(Win32PrioritySeparationVerdict.ExoticValuePlacebo, true,
            $"Win32PrioritySeparation vaut {win32PrioritySeparation} : une valeur « gaming » exotique (ni " +
            "« Les programmes » 0x26, ni « Les services d'arrière-plan » 0x18). Ces valeurs issues de guides " +
            "n'apportent aucun gain fiable et peuvent déséquilibrer l'ordonnancement. Revenez au défaut " +
            "« Les programmes » (0x26 = 38)." + Guidance);
    }
}
