namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État du Resizable BAR (AMD Smart Access Memory).</summary>
public enum ResizableBarVerdict
{
    /// <summary>Activé : rien à changer.</summary>
    Enabled,
    /// <summary>Compatible et plateforme prête mais désactivé : activation possible (bénéfice variable).</summary>
    DisabledButSupported,
    /// <summary>Compatible mais la plateforme (UEFI / Above 4G) n'est pas prête.</summary>
    PlatformNotReady,
    /// <summary>GPU non compatible.</summary>
    Unsupported
}

/// <summary>Bilan du Resizable BAR + conseil guidé.</summary>
public sealed record ResizableBarAdvice(
    ResizableBarVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le Resizable BAR (ReBAR) / AMD Smart Access Memory (SAM), qui laisse le CPU
/// accéder à toute la VRAM d'un coup plutôt que par fenêtres de 256 Mio (spec fiche 20 / GPU + BIOS). Il
/// exige un GPU compatible (RTX 30+ ou RX 6000+), un mode UEFI (CSM désactivé) et « Above 4G Decoding »
/// au BIOS, et s'active au BIOS.
///
/// <para><b>Honnêteté (fiche 00) :</b> le bénéfice est VARIABLE selon les jeux — certains gagnent, beaucoup
/// ne changent pas, quelques-uns régressent (NVIDIA ne l'active par défaut que sur une liste de jeux) —
/// ce que l'avis dit sans jamais promettre un nombre de FPS. L'application ne modifie PAS le BIOS : conseil
/// guidé et réversible. Un GPU non compatible ou une plateforme non prête donne une réponse franche plutôt
/// qu'une incitation à l'aveugle.</para>
/// </summary>
public static class ResizableBarAdvisor
{
    public static ResizableBarAdvice Advise(bool gpuSupports, bool enabled, bool platformReady)
    {
        if (!gpuSupports)
        {
            return new ResizableBarAdvice(ResizableBarVerdict.Unsupported, false,
                "Le GPU ne prend pas en charge le Resizable BAR (nécessite une RTX 30 ou plus récente, ou une " +
                "RX 6000 ou plus récente). Rien à faire.");
        }

        if (enabled)
        {
            return new ResizableBarAdvice(ResizableBarVerdict.Enabled, false,
                "Le Resizable BAR est activé : c'est le réglage attendu sur GPU compatible. Le bénéfice reste " +
                "VARIABLE selon les jeux (certains gagnent, beaucoup ne changent pas, quelques-uns régressent) ; " +
                "rien à changer.");
        }

        if (!platformReady)
        {
            return new ResizableBarAdvice(ResizableBarVerdict.PlatformNotReady, false,
                "GPU compatible, mais la plateforme n'est pas prête : le Resizable BAR exige le mode UEFI (CSM " +
                "désactivé) et « Above 4G Decoding » au BIOS. À préparer AVANT de pouvoir l'activer. Guidé — " +
                "l'application ne modifie pas le BIOS.");
        }

        return new ResizableBarAdvice(ResizableBarVerdict.DisabledButSupported, true,
            "GPU compatible et plateforme prête, mais le Resizable BAR est désactivé. Vous pouvez l'activer au " +
            "BIOS (« Re-Size BAR Support » + « Above 4G Decoding »). Le bénéfice est VARIABLE selon les jeux — " +
            "souvent nul, rarement négatif —, donc à tester plutôt qu'à tenir pour acquis ; aucune promesse de " +
            "FPS. Guidé et réversible : l'application ne modifie pas le BIOS.");
    }
}
