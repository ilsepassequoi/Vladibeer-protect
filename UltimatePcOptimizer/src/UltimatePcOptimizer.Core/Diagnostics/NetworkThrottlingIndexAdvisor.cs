namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict anti-placebo sur la valeur MMCSS <c>NetworkThrottlingIndex</c>.</summary>
public enum NetworkThrottlingVerdict
{
    /// <summary>Valeur par défaut (10) : saine, à laisser.</summary>
    DefaultHealthy,
    /// <summary>Désactivée (0xFFFFFFFF) : placebo inoffensif, aucun gain ; restauration optionnelle.</summary>
    DisabledPlacebo,
    /// <summary>Au-dessus du défaut (11 .. 0xFFFFFFFE) : non standard, marginal, aucun bénéfice fiable.</summary>
    RaisedModestly,
    /// <summary>En dessous du défaut (&lt; 10) : throttle resserré, risque de sur-limiter le réseau.</summary>
    LoweredBelowDefault,
    /// <summary>Hors plage d'un DWORD (&lt; 0 ou &gt; 0xFFFFFFFF) : anormale.</summary>
    OutOfRange
}

/// <summary>Bilan de la valeur MMCSS NetworkThrottlingIndex + conseil guidé.</summary>
public sealed record NetworkThrottlingIndexAdvice(
    NetworkThrottlingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur la valeur <c>NetworkThrottlingIndex</c> du planificateur de
/// classe multimédia (MMCSS) — HKLM\...\Multimedia\SystemProfile (spec thème réseau, section I + règle de
/// vérité fiche 00). Par défaut (10), Windows limite le traitement des paquets réseau NON multimédia à environ
/// 10 paquets par milliseconde PENDANT la lecture d'un flux multimédia, pour que les threads audio/vidéo ne
/// soient pas affamés par une forte activité réseau. Le réglage « optimiseur » classique met la valeur à
/// 0xFFFFFFFF (désactivation du throttle).
///
/// <para>Position honnête, distincte de <c>NagleAdvisor</c> (pile TCP par interface) et de
/// <c>MmcssResponsivenessAdvisor</c> (autre valeur du même SystemProfile) :
/// <list type="bullet">
/// <item>Le défaut (10) suffit très largement : ~10 paquets/ms représentent bien plus que le débit de paquets
/// d'un jeu en ligne, donc le throttle ne limite quasiment jamais le jeu.</item>
/// <item>Désactiver (0xFFFFFFFF) est le plus souvent un placebo inoffensif : aucun gain fiable, aucun gain de
/// FPS ; ce n'est pertinent que dans des cas étroits de très fort débit réseau combiné à de la lecture
/// multimédia. Restaurer le défaut est raisonnable mais sans urgence.</item>
/// <item>Une valeur INFÉRIEURE au défaut resserre le throttle (moins de paquets non multimédia traités pendant
/// la lecture) et peut sur-limiter le réseau quand un flux audio/vidéo tourne : mieux vaut revenir au
/// défaut.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; on ne pousse jamais à désactiver « pour la
/// perf ». Valeur de registre HKLM (administrateur) ; l'application ne l'écrit pas, elle oriente de façon
/// guidée et réversible. Une valeur hors de la plage d'un DWORD est signalée comme anormale plutôt
/// qu'interprétée.</para>
/// </summary>
public static class NetworkThrottlingIndexAdvisor
{
    /// <summary>Valeur par défaut de Windows.</summary>
    public const long WindowsDefault = 10;

    /// <summary>Valeur qui désactive le throttle (0xFFFFFFFF).</summary>
    public const long DisabledValue = 0xFFFFFFFFL;

    private const string Guidance =
        " Valeur de registre sous HKLM (Multimedia\\SystemProfile\\NetworkThrottlingIndex), administrateur " +
        "requis ; l'application ne l'écrit pas, elle oriente. Aucune promesse de FPS.";

    public static NetworkThrottlingIndexAdvice Advise(long networkThrottlingIndex)
    {
        if (networkThrottlingIndex < 0 || networkThrottlingIndex > DisabledValue)
        {
            return new NetworkThrottlingIndexAdvice(NetworkThrottlingVerdict.OutOfRange, true,
                $"La valeur NetworkThrottlingIndex ({networkThrottlingIndex}) est hors de la plage d'un DWORD " +
                "(0 à 4294967295) : c'est anormal. Restaurez le défaut de Windows (10)." + Guidance);
        }

        if (networkThrottlingIndex == WindowsDefault)
        {
            return new NetworkThrottlingIndexAdvice(NetworkThrottlingVerdict.DefaultHealthy, false,
                "NetworkThrottlingIndex est à sa valeur par défaut (10) : saine. Le throttle ne limite " +
                "quasiment jamais un jeu en ligne (bien au-dessus de son débit de paquets) ; rien à changer." +
                Guidance);
        }

        if (networkThrottlingIndex == DisabledValue)
        {
            return new NetworkThrottlingIndexAdvice(NetworkThrottlingVerdict.DisabledPlacebo, false,
                "NetworkThrottlingIndex est désactivé (0xFFFFFFFF). C'est le plus souvent un placebo inoffensif : " +
                "aucun gain fiable en jeu, aucun gain de FPS — pertinent seulement en cas de très fort débit " +
                "réseau combiné à de la lecture multimédia. Revenir au défaut (10) est raisonnable, mais sans " +
                "urgence." + Guidance);
        }

        if (networkThrottlingIndex < WindowsDefault)
        {
            return new NetworkThrottlingIndexAdvice(NetworkThrottlingVerdict.LoweredBelowDefault, true,
                $"NetworkThrottlingIndex ({networkThrottlingIndex}) est en dessous du défaut : le throttle est " +
                "resserré, Windows traite MOINS de paquets non multimédia pendant la lecture d'un flux, ce qui " +
                "peut sur-limiter le réseau quand un son/une vidéo tourne. Revenez au défaut (10)." + Guidance);
        }

        return new NetworkThrottlingIndexAdvice(NetworkThrottlingVerdict.RaisedModestly, false,
            $"NetworkThrottlingIndex ({networkThrottlingIndex}) est au-dessus du défaut sans être « désactivé » : " +
            "valeur non standard, à l'effet marginal et sans bénéfice fiable. Vous pouvez revenir au défaut (10) " +
            "par cohérence." + Guidance);
    }
}
