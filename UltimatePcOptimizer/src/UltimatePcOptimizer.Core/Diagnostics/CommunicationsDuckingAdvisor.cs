using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Réglage Windows « Lorsque Windows détecte une activité de communication ».</summary>
public enum CommunicationsDuckingMode
{
    /// <summary>Réduire de 80 % le volume des autres sons (défaut Windows).</summary>
    ReduceBy80,
    /// <summary>Réduire de 50 % le volume des autres sons.</summary>
    ReduceBy50,
    /// <summary>Couper entièrement les autres sons.</summary>
    MuteOthers,
    /// <summary>Ne rien faire.</summary>
    DoNothing
}

/// <summary>Verdict sur l'atténuation automatique des sons pendant les communications.</summary>
public enum CommunicationsDuckingVerdict
{
    /// <summary>« Ne rien faire » : aucun ducking automatique, idéal pour jeu/stream.</summary>
    AlreadyDoNothing,
    /// <summary>Un mode d'atténuation est actif : il peut baisser l'audio du jeu/stream.</summary>
    DuckingActiveConsiderDoNothing
}

/// <summary>Bilan de l'atténuation de communication + conseil guidé.</summary>
public sealed record CommunicationsDuckingAdvice(
    CommunicationsDuckingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le réglage Windows « Lorsque Windows détecte une activité de communication »
/// (onglet Communications du Son classique), qui ATTÉNUE automatiquement les autres sons quand une appli
/// de communication (Discord, Teams, appel…) est active (spec fiche 23/compl. — audio + règle de vérité
/// fiche 00). Distinct de <c>AudioExclusiveModeAdvisor</c> (contrôle exclusif du périphérique) et de
/// <c>SpatialAudioAdvisor</c> (spatialisation).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Ce n'est PAS un réglage de performance ni de FPS : il ne touche que le mixage du volume.</item>
/// <item>Par défaut, Windows réduit de 80 % les autres sons dès qu'il croit détecter une communication,
/// ce qui baisse l'audio du jeu ou du stream de façon intempestive (faux positifs fréquents avec le chat
/// vocal). Pour le jeu compétitif et surtout le streaming, « Ne rien faire » évite ce ducking.</item>
/// <item>Contrepartie honnête : avec « Ne rien faire », Windows ne baissera plus automatiquement la musique
/// pendant un appel — à vous de gérer les volumes. C'est une préférence, pas une obligation.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; cadré en mixage audio. Le changement n'est
/// suggéré que lorsqu'un mode d'atténuation est actif. Réglage guidé (Panneau de configuration Son > onglet
/// Communications) ; l'application ne modifie rien. Le scénario n'ajuste que la formulation.</para>
/// </summary>
public static class CommunicationsDuckingAdvisor
{
    private const string Guidance =
        " Réglage guidé (Panneau de configuration > Son > onglet Communications) ; l'application ne modifie " +
        "rien. Ce n'est pas un réglage de performance : aucune promesse de FPS.";

    public static CommunicationsDuckingAdvice Advise(CommunicationsDuckingMode mode, UsageScenario scenario)
    {
        if (mode == CommunicationsDuckingMode.DoNothing)
        {
            return new CommunicationsDuckingAdvice(CommunicationsDuckingVerdict.AlreadyDoNothing, false,
                "L'atténuation automatique est sur « Ne rien faire » : Windows ne baisse pas l'audio du jeu ou " +
                "du stream quand il détecte une communication. C'est le réglage idéal ici ; à vous de gérer " +
                "les volumes à la main." + Guidance);
        }

        string current = mode switch
        {
            CommunicationsDuckingMode.ReduceBy80 => "réduire de 80 % (défaut Windows)",
            CommunicationsDuckingMode.ReduceBy50 => "réduire de 50 %",
            CommunicationsDuckingMode.MuteOthers => "couper les autres sons",
            _ => mode.ToString()
        };

        string streamNote = scenario == UsageScenario.Streaming
            ? " En streaming, c'est particulièrement gênant : l'audio capté chute dès que le chat vocal parle."
            : scenario is UsageScenario.Competitive or UsageScenario.Mixed
                ? " En jeu, les repères sonores peuvent baisser au mauvais moment."
                : string.Empty;

        return new CommunicationsDuckingAdvice(CommunicationsDuckingVerdict.DuckingActiveConsiderDoNothing, true,
            $"L'atténuation automatique est réglée sur « {current} » : Windows baisse les autres sons dès qu'il " +
            "croit détecter une communication (faux positifs fréquents avec le chat vocal), ce qui fait chuter " +
            "l'audio du jeu/stream de façon intempestive. Passez-la sur « Ne rien faire »." + streamNote +
            Guidance);
    }
}
