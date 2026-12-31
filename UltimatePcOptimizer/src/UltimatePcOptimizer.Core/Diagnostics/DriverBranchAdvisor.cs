using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Branche de pilote graphique NVIDIA installée.</summary>
public enum DriverBranch
{
    /// <summary>Branche inconnue / non détectée.</summary>
    Unknown,
    /// <summary>Game Ready : optimisations par jeu, publications fréquentes.</summary>
    GameReady,
    /// <summary>Studio : validé pour les applications créatives, publications plus espacées.</summary>
    Studio
}

/// <summary>Verdict sur la branche de pilote graphique vis-à-vis du scénario d'usage.</summary>
public enum DriverBranchVerdict
{
    /// <summary>GPU non NVIDIA : la distinction Game Ready / Studio n'existe pas.</summary>
    NotApplicableNonNvidia,
    /// <summary>Branche inconnue : rien à conseiller.</summary>
    Unknown,
    /// <summary>Sur Game Ready : défaut sûr, adapté à tous les scénarios.</summary>
    GameReadyAppropriate,
    /// <summary>Sur Studio en usage jeu : Game Ready apporterait les optimisations par jeu à temps (gain modeste).</summary>
    StudioSuggestGameReadyForGaming,
    /// <summary>Sur Studio en streaming/mixte : préférence valable pour qui privilégie la stabilité des apps créatives.</summary>
    StudioPreferenceOk
}

/// <summary>Bilan de la branche de pilote + conseil guidé.</summary>
public sealed record DriverBranchAdvice(
    DriverBranchVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le choix de la branche de pilote graphique NVIDIA — Game Ready vs Studio — selon
/// le scénario d'usage (spec fiches 53–62, pilotes). La distinction n'existe que chez NVIDIA :
/// <list type="bullet">
/// <item><b>Game Ready</b> : publié plus souvent, avec des optimisations et profils le jour de la sortie des
/// jeux ; défaut sûr pour le jeu.</item>
/// <item><b>Studio</b> : validé pour une liste d'applications créatives (montage, 3D), publié moins souvent,
/// privilégie la stabilité au détriment du support jour-un des nouveaux jeux.</item>
/// </list>
///
/// <para><b>Honnêteté (fiche 00) :</b> l'écart réel est MODESTE — les deux branches partagent le même socle et
/// sont stables ; aucune promesse de FPS n'est faite (le gain d'une optimisation par jeu varie et n'est pas
/// chiffré ici). Game Ready est le défaut sûr pour tous les scénarios ; Studio reste une PRÉFÉRENCE valable
/// pour qui fait aussi de la création lourde et privilégie l'espacement des mises à jour — on ne pousse donc
/// pas à changer dans ce cas. Pour un GPU non NVIDIA, la distinction ne s'applique pas (verdict dédié).
/// L'application ne change pas de pilote : elle oriente, de façon guidée et réversible (réinstallation via
/// l'app NVIDIA / GeForce Experience). Branche non détectée → inconnu, jamais un faux conseil.</para>
/// </summary>
public static class DriverBranchAdvisor
{
    private const string Guidance =
        " Choix guidé : application NVIDIA (ou GeForce Experience) → Pilotes. L'application ne change pas de " +
        "pilote. Aucune promesse de FPS.";

    public static DriverBranchAdvice Advise(bool gpuIsNvidia, DriverBranch branch, UsageScenario scenario)
    {
        if (!gpuIsNvidia)
        {
            return new DriverBranchAdvice(DriverBranchVerdict.NotApplicableNonNvidia, false,
                "La distinction Game Ready / Studio est propre à NVIDIA ; sur un GPU AMD ou Intel, il n'y a qu'une " +
                "branche de pilote (gardez simplement le pilote recommandé à jour). Rien à faire ici. " +
                "Aucune promesse de FPS.");
        }

        if (branch == DriverBranch.Unknown)
        {
            return new DriverBranchAdvice(DriverBranchVerdict.Unknown, false,
                "Branche de pilote non détectée : impossible de dire si vous êtes sur Game Ready ou Studio. " +
                "Rien à conseiller tant que la branche n'est pas connue. Aucune promesse de FPS.");
        }

        if (branch == DriverBranch.GameReady)
        {
            return new DriverBranchAdvice(DriverBranchVerdict.GameReadyAppropriate, false,
                "Vous êtes sur la branche Game Ready : c'est le défaut sûr, adapté au jeu comme au streaming " +
                "(publications fréquentes, optimisations et profils le jour de la sortie des jeux). Rien à " +
                "changer. L'écart avec Studio est modeste — les deux sont stables." + Guidance);
        }

        // branch == Studio
        bool creatorScenario = scenario is UsageScenario.Streaming or UsageScenario.Mixed;
        if (creatorScenario)
        {
            return new DriverBranchAdvice(DriverBranchVerdict.StudioPreferenceOk, false,
                "Vous êtes sur la branche Studio. En streaming/usage mixte, c'est une préférence valable si vous " +
                "faites aussi de la création lourde (montage, 3D) et privilégiez la stabilité et des mises à jour " +
                "plus espacées. Game Ready resterait un bon choix pour le jeu, mais rien ne presse de changer — " +
                "l'écart est modeste." + Guidance);
        }

        return new DriverBranchAdvice(DriverBranchVerdict.StudioSuggestGameReadyForGaming, true,
            "Vous êtes sur la branche Studio en usage principalement jeu. Game Ready apporterait les optimisations " +
            "et profils par jeu dès la sortie des titres, ce que Studio n'intègre que plus tard ; à envisager si " +
            "vous jouez aux nouveautés. Le gain concret varie selon les jeux et n'est pas chiffré — les deux " +
            "branches sont stables. Choix guidé, réversible." + Guidance);
    }
}
