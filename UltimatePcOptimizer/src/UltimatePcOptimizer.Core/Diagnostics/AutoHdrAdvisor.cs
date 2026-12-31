namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la conversion SDR vers HDR des jeux (Auto HDR Windows / RTX HDR NVIDIA).</summary>
public enum AutoHdrVerdict
{
    /// <summary>HDR de l'écran désactivé : la conversion ne peut rien faire (prérequis).</summary>
    NotApplicableHdrOff,
    /// <summary>HDR actif, conversion désactivée : option à essayer au cas par cas.</summary>
    OptionalTryPerTitle,
    /// <summary>Conversion active mais rendu délavé/faux sur certains jeux : la désactiver pour ces titres.</summary>
    DisablePerTitleWhereWrong,
    /// <summary>Conversion active et rendu satisfaisant : à garder (attention au coût GPU de RTX HDR).</summary>
    KeepEnjoyWatchGpuCost
}

/// <summary>Bilan de la conversion SDR vers HDR + conseil guidé.</summary>
public sealed record AutoHdrAdvice(
    AutoHdrVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la CONVERSION SDR vers HDR des jeux — l'« Auto HDR » de Windows 11 et le « RTX HDR »
/// du pilote NVIDIA, qui appliquent un rendu HDR à des jeux conçus en SDR (spec fiche 23 — affichage + règle de
/// vérité fiche 00). Distinct de <see cref="HdrAdvisor"/>, qui porte sur l'interrupteur « Utiliser le HDR » du
/// bureau (contenus HDR natifs et délavage du SDR) : ici, il s'agit du rehaussement des jeux SDR.
///
/// <para>Points honnêtes :
/// <list type="bullet">
/// <item>Ces fonctions n'ont d'effet que si le HDR de l'écran est DÉJÀ activé (prérequis). Écran/HDR éteint →
/// rien à régler ici.</item>
/// <item>Le résultat VARIE fortement d'un titre à l'autre : certains jeux SDR gagnent en profondeur, d'autres
/// paraissent délavés ou sursaturés. À juger À L'ŒIL, jeu par jeu.</item>
/// <item>Le « RTX HDR » du pilote a un petit coût GPU (traitement d'image) ; l'« Auto HDR » de Windows est en
/// général plus léger. Aucune des deux n'augmente la cadence.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> c'est une affaire de QUALITÉ d'image et de PRÉFÉRENCE, jamais de FPS. Le
/// changement n'est suggéré que lorsque la conversion est active ET que le rendu paraît faux sur certains
/// titres (la désactiver pour ceux-là) ; l'essai est présenté comme une option, pas comme un défaut. Réglage
/// guidé (Paramètres Windows / application NVIDIA, au cas par cas) ; l'application ne modifie rien.</para>
/// </summary>
public static class AutoHdrAdvisor
{
    private const string Guidance =
        " Réglage guidé (Auto HDR dans Paramètres Windows, ou RTX HDR dans l'application NVIDIA, au cas par cas), " +
        "réversible ; l'application ne modifie rien. Affaire de qualité d'image et de préférence, pas de cadence : " +
        "aucune promesse de FPS.";

    public static AutoHdrAdvice Advise(bool displayHdrActive, bool conversionEnabled, bool looksWrongOnSomeTitles)
    {
        if (!displayHdrActive)
        {
            return new AutoHdrAdvice(AutoHdrVerdict.NotApplicableHdrOff, false,
                "Le HDR de l'écran est désactivé : l'Auto HDR de Windows et le RTX HDR de NVIDIA ne peuvent rien " +
                "faire tant que le HDR n'est pas activé. Si vous voulez rehausser des jeux SDR, activez d'abord le " +
                "HDR de l'écran (voir le conseil HDR), puis revenez essayer la conversion au cas par cas." + Guidance);
        }

        if (!conversionEnabled)
        {
            return new AutoHdrAdvice(AutoHdrVerdict.OptionalTryPerTitle, false,
                "Le HDR est actif mais la conversion SDR vers HDR est désactivée : c'est une option à essayer, pas " +
                "un défaut. Vous pouvez activer l'Auto HDR (Windows) ou le RTX HDR (NVIDIA) et juger À L'ŒIL, jeu " +
                "par jeu — certains titres SDR y gagnent, d'autres paraissent délavés. Gardez à l'esprit le petit " +
                "coût GPU du RTX HDR." + Guidance);
        }

        if (looksWrongOnSomeTitles)
        {
            return new AutoHdrAdvice(AutoHdrVerdict.DisablePerTitleWhereWrong, true,
                "La conversion SDR vers HDR est active et certains jeux paraissent délavés ou sursaturés : le " +
                "résultat varie d'un titre à l'autre. Désactivez l'Auto HDR / le RTX HDR POUR CES JEUX précis " +
                "(réglage par titre) et gardez-le là où le rendu vous plaît ; ce n'est pas un réglage tout ou " +
                "rien." + Guidance);
        }

        return new AutoHdrAdvice(AutoHdrVerdict.KeepEnjoyWatchGpuCost, false,
            "La conversion SDR vers HDR est active et le rendu vous convient : à garder. Si vous utilisez le RTX " +
            "HDR et que la marge GPU est juste sur un jeu exigeant, sachez qu'il a un petit coût de traitement " +
            "d'image ; l'Auto HDR de Windows est en général plus léger." + Guidance);
    }
}
