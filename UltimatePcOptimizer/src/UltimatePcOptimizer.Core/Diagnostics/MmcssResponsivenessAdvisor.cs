namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict anti-placebo sur la valeur MMCSS <c>SystemResponsiveness</c>.</summary>
public enum MmcssResponsivenessVerdict
{
    /// <summary>Valeur par défaut de Windows (20) : saine, à laisser.</summary>
    DefaultHealthy,
    /// <summary>Valeur abaissée (1 à 19) : réserve réduite, effet marginal, pas de gain fiable.</summary>
    LoweredModestly,
    /// <summary>Mise à 0 : retire la réserve multimédia → risque de craquements audio, à restaurer.</summary>
    SetToZeroRisky,
    /// <summary>Valeur hors plage (négative ou &gt; 100) : anormale, à restaurer au défaut.</summary>
    UnusualValue
}

/// <summary>Bilan de la valeur MMCSS SystemResponsiveness + conseil guidé.</summary>
public sealed record MmcssResponsivenessAdvice(
    MmcssResponsivenessVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur la valeur <c>SystemResponsiveness</c> du planificateur de
/// classe multimédia (MMCSS) — HKLM\...\Multimedia\SystemProfile (spec fiche 34/compl. + règle de vérité
/// fiche 00). Cette valeur (un pourcentage, défaut 20 sur Windows client) réserve une part du temps CPU aux
/// tâches multimédia de FOND ; le reste du temps, MMCSS élève la priorité des threads multimédia enregistrés,
/// dont la tâche « Games ». « Mettre SystemResponsiveness à 0 pour gagner des FPS » est un réglage placebo
/// répandu.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>La valeur par défaut (20) est saine : MMCSS gère déjà la priorité des threads de jeu enregistrés.</item>
/// <item>La mettre à 0 retire la réserve destinée au multimédia de fond (notamment l'audio) : cela peut
/// provoquer des craquements ou des coupures de son, SANS gain de FPS — c'est le piège classique.</item>
/// <item>Une valeur abaissée mais non nulle (ex. 10) a un effet marginal et aucun gain fiable en jeu ; on
/// peut la laisser ou revenir à 20 par prudence.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; on ne pousse jamais vers 0 « pour la perf » —
/// au contraire, on en détourne. La valeur vit sous HKLM et exige l'administrateur ; l'application ne l'écrit
/// pas, elle oriente de façon guidée et réversible. Une valeur hors plage (négative ou &gt; 100) est signalée
/// comme anormale plutôt qu'interprétée.</para>
/// </summary>
public static class MmcssResponsivenessAdvisor
{
    /// <summary>Valeur par défaut de Windows client.</summary>
    public const int WindowsDefault = 20;

    private const string Guidance =
        " Valeur de registre sous HKLM (Multimedia\\SystemProfile\\SystemResponsiveness), administrateur requis ; " +
        "l'application ne l'écrit pas, elle oriente seulement. Aucune promesse de FPS.";

    public static MmcssResponsivenessAdvice Advise(int systemResponsivenessPercent)
    {
        if (systemResponsivenessPercent < 0 || systemResponsivenessPercent > 100)
        {
            return new MmcssResponsivenessAdvice(MmcssResponsivenessVerdict.UnusualValue, true,
                $"La valeur SystemResponsiveness ({systemResponsivenessPercent}) est hors de la plage attendue " +
                "(0 à 100 %) : c'est anormal, probablement une écriture tierce. Restaurez le défaut de Windows " +
                "(20)." + Guidance);
        }

        if (systemResponsivenessPercent == 0)
        {
            return new MmcssResponsivenessAdvice(MmcssResponsivenessVerdict.SetToZeroRisky, true,
                "SystemResponsiveness est à 0 : cela retire la réserve de temps CPU destinée au multimédia de " +
                "fond (notamment l'audio) et peut provoquer des craquements ou des coupures de son, sans aucun " +
                "gain de FPS. C'est un placebo répandu — restaurez la valeur par défaut de Windows (20)." +
                Guidance);
        }

        if (systemResponsivenessPercent == WindowsDefault)
        {
            return new MmcssResponsivenessAdvice(MmcssResponsivenessVerdict.DefaultHealthy, false,
                "SystemResponsiveness est à sa valeur par défaut (20) : saine. MMCSS gère déjà la priorité des " +
                "threads de jeu enregistrés (tâche « Games ») ; rien à changer — et surtout, ne la mettez pas à " +
                "0." + Guidance);
        }

        return new MmcssResponsivenessAdvice(MmcssResponsivenessVerdict.LoweredModestly, false,
            $"SystemResponsiveness est abaissée ({systemResponsivenessPercent}) : la réserve pour le multimédia " +
            "de fond est réduite. L'effet est marginal et n'apporte aucun gain fiable en jeu ; vous pouvez la " +
            "laisser ou revenir à 20 par prudence (une réserve nulle risquerait des soucis audio)." + Guidance);
    }
}
