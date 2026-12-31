namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Mode de contrôle de la tessellation au niveau du pilote GPU.</summary>
public enum TessellationDriverMode
{
    /// <summary>Contrôlée par l'application (réglage du jeu).</summary>
    AppControlled,
    /// <summary>Forcée / plafonnée par le pilote (override global).</summary>
    Override
}

/// <summary>Verdict sur le réglage de tessellation.</summary>
public enum TessellationVerdict
{
    /// <summary>Jeu sur-tessellant + contrôlée par l'app : plafonner dans le pilote (correctif ciblé).</summary>
    CapInDriverForOverTessellation,
    /// <summary>Jeu sur-tessellant + déjà plafonnée dans le pilote : bon, c'est le correctif ciblé.</summary>
    OverrideAlreadySetGood,
    /// <summary>Jeu non sur-tessellant + override global : reconsidérer, un plafond global dégrade le détail.</summary>
    OverrideBlanketReconsider,
    /// <summary>Jeu non sur-tessellant + GPU goulot : baisser le réglage du jeu donne un gain modeste.</summary>
    AppControlledLowerInGameModest,
    /// <summary>Jeu non sur-tessellant + marge : laisser l'app décider, c'est correct.</summary>
    AppControlledFine
}

/// <summary>Bilan du réglage de tessellation + conseil guidé.</summary>
public sealed record TessellationAdvice(
    TessellationVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la TESSELLATION — subdivision des surfaces pour ajouter du détail géométrique —
/// selon le mode de contrôle au niveau du pilote (app ou override global), le fait d'être limité par le GPU,
/// et le fait que le jeu soit connu pour SUR-tesseller (spec fiches 53–62 — réglages graphiques + règle de
/// vérité fiche 00).
///
/// <para>Position honnête, à double sens (anti-placebo dans les deux directions) :
/// <list type="bullet">
/// <item>Quelques jeux sur-tessellent (facteurs absurdes, géométrie hors écran) et gaspillent du GPU :
/// plafonner la tessellation DANS LE PILOTE (ex. 8x–16x) rend du budget avec peu de perte visible. C'est un
/// correctif CIBLÉ, pas un gain universel.</item>
/// <item>À l'inverse, forcer un plafond GLOBAL sur un jeu bien optimisé réduit le détail géométrique sans
/// vraie raison : mieux vaut revenir au contrôle par l'application.</item>
/// <item>Pour la plupart des jeux modernes : laisser l'app décider ; baisser le réglage en jeu n'est qu'un
/// levier modeste.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — un plafond pilote n'aide que les titres qui
/// sur-tessellent, et nuit ailleurs. Guidé (réglage du jeu ou panneau du pilote) ; l'application ne modifie
/// rien. À mettre en regard des autres leviers GPU (<see cref="GraphicsSettingsReport"/>,
/// <see cref="AntiAliasingAdvisor"/>).</para>
/// </summary>
public static class TessellationAdvisor
{
    private const string Guidance =
        " Réglage guidé (réglage du jeu ou panneau du pilote) ; l'application ne modifie rien. Un plafond de " +
        "tessellation n'aide que les jeux qui sur-tessellent : aucune promesse de FPS.";

    public static TessellationAdvice Advise(
        TessellationDriverMode driverMode, bool gpuBoundWantsMoreFrames, bool gameKnownToOverTessellate)
    {
        if (gameKnownToOverTessellate)
        {
            return driverMode == TessellationDriverMode.AppControlled
                ? new TessellationAdvice(TessellationVerdict.CapInDriverForOverTessellation, true,
                    "Ce jeu est connu pour sur-tesseller (facteurs très élevés, souvent peu visibles). " +
                    "Plafonnez la tessellation dans le pilote GPU (ex. 8x ou 16x) : vous récupérez du budget " +
                    "GPU gaspillé avec peu de perte visible. C'est un correctif ciblé pour ce titre." + Guidance)
                : new TessellationAdvice(TessellationVerdict.OverrideAlreadySetGood, false,
                    "Ce jeu sur-tesselle et vous avez déjà plafonné la tessellation dans le pilote : c'est le " +
                    "bon correctif ciblé, rien à changer." + Guidance);
        }

        if (driverMode == TessellationDriverMode.Override)
        {
            return new TessellationAdvice(TessellationVerdict.OverrideBlanketReconsider, true,
                "Vous forcez un plafond de tessellation global alors que ce jeu n'est pas un sur-tessellant " +
                "connu : un plafond global peut réduire le détail géométrique des jeux bien optimisés. " +
                "Revenez au contrôle par l'application, et ne plafonnez dans le pilote que les titres qui en " +
                "ont besoin." + Guidance);
        }

        return gpuBoundWantsMoreFrames
            ? new TessellationAdvice(TessellationVerdict.AppControlledLowerInGameModest, false,
                "Tessellation contrôlée par l'application et GPU limitant : baisser le réglage de tessellation " +
                "en jeu donne un gain modeste. Ce n'est pas un gros levier — regardez d'abord ombres, lancer " +
                "de rayons ou résolution." + Guidance)
            : new TessellationAdvice(TessellationVerdict.AppControlledFine, false,
                "Tessellation contrôlée par l'application avec de la marge GPU : laissez le jeu décider, c'est " +
                "correct. Inutile de forcer un plafond dans le pilote." + Guidance);
    }
}
