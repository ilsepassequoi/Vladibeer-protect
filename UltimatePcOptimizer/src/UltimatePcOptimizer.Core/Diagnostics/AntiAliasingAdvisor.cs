namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Méthode d'anticrénelage (anti-aliasing) actuellement utilisée.</summary>
public enum AntiAliasingMethod
{
    /// <summary>Aucun anticrénelage.</summary>
    Off,
    /// <summary>FXAA : post-traitement très bon marché, mais floute toute l'image.</summary>
    Fxaa,
    /// <summary>SMAA : post-traitement bon marché, meilleure netteté que FXAA.</summary>
    Smaa,
    /// <summary>MSAA : multi-échantillonnage des bords géométriques, coûteux.</summary>
    Msaa,
    /// <summary>TAA : temporel, nettoie bien mais peut flouter / laisser des traînées en mouvement.</summary>
    Taa,
    /// <summary>DLAA / DLSS en mode anticrénelage : qualité IA à la résolution native (GPU compatible requis).</summary>
    DlaaOrDlssAa
}

/// <summary>Verdict sur le choix de la méthode d'anticrénelage.</summary>
public enum AntiAliasingVerdict
{
    /// <summary>GPU goulot + MSAA : baisser depuis cette méthode coûteuse pour libérer du budget.</summary>
    LowerFromExpensiveMsaa,
    /// <summary>GPU goulot + déjà désactivé : l'anticrénelage ne coûte rien, chercher ailleurs.</summary>
    AlreadyOffLookElsewhere,
    /// <summary>GPU goulot + méthode déjà bon marché : l'anticrénelage n'est pas le gros levier.</summary>
    CheapAaLookElsewhere,
    /// <summary>Désactivé (hors chasse aux images) : netteté/perf max mais crénelage attendu.</summary>
    OffExpectJaggies,
    /// <summary>FXAA : floute toute l'image, préférer SMAA (même coût, plus net).</summary>
    FxaaBlursPreferSmaa,
    /// <summary>MSAA (hors chasse aux images) : coûteux et incomplet en rendu moderne.</summary>
    MsaaExpensiveConsiderCheaper,
    /// <summary>SMAA / TAA / DLAA sans plainte : bon équilibre, garder.</summary>
    GoodBalanceKeep
}

/// <summary>Bilan de l'anticrénelage + conseil guidé.</summary>
public sealed record AntiAliasingAdvice(
    AntiAliasingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le choix de la MÉTHODE D'ANTICRÉNELAGE (anti-aliasing) d'un jeu — qui lisse les
/// bords crénelés au prix de performance et parfois de netteté — d'après la méthode active et le fait d'être
/// limité par le GPU et de vouloir plus d'images (spec fiches 53–62 — réglages graphiques + règle de vérité
/// fiche 00).
///
/// <para>Position honnête : il n'existe pas de « meilleur » anticrénelage universel, c'est un ARBITRAGE
/// netteté / performance.
/// <list type="bullet">
/// <item>MSAA échantillonne les bords géométriques : coûteux et souvent incomplet en rendu différé moderne
/// (il rate le crénelage de shaders/transparences).</item>
/// <item>FXAA est quasi gratuit mais floute toute l'image ; SMAA, même coût, est plus net.</item>
/// <item>TAA nettoie la plupart du crénelage pour peu cher mais peut flouter ou laisser des traînées en
/// mouvement ; DLAA / DLSS-anticrénelage donne la meilleure qualité (GPU compatible requis).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée — baisser l'anticrénelage rend du
/// budget GPU quand le GPU est le goulot, au prix de bords crénelés ; ce n'est pas un gain magique, et sur
/// une méthode déjà bon marché ce n'est pas le gros levier (voir plutôt la résolution de rendu ou la
/// reconstruction). Guidé (options du jeu / panneau du pilote) ; l'application ne modifie rien. Distinct de
/// <see cref="UpscalingAdvisor"/> (reconstruction DLSS/FSR) et de <see cref="TextureFilteringAdvisor"/>
/// (filtrage anisotrope).</para>
/// </summary>
public static class AntiAliasingAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu / panneau du pilote) ; l'application ne modifie rien. L'anticrénelage " +
        "est un arbitrage netteté/performance, sans promesse de FPS.";

    public static AntiAliasingAdvice Advise(AntiAliasingMethod method, bool gpuBoundWantsMoreFrames)
    {
        if (gpuBoundWantsMoreFrames)
        {
            if (method == AntiAliasingMethod.Msaa)
            {
                return new AntiAliasingAdvice(AntiAliasingVerdict.LowerFromExpensiveMsaa, true,
                    "GPU limitant et vous voulez plus d'images : le MSAA est la méthode la plus coûteuse. " +
                    "Passer à un anticrénelage temporel/post (TAA ou SMAA), voire le désactiver, rend du budget " +
                    "GPU — au prix de bords plus crénelés. Arbitrage, pas un gain magique." + Guidance);
            }

            if (method == AntiAliasingMethod.Off)
            {
                return new AntiAliasingAdvice(AntiAliasingVerdict.AlreadyOffLookElsewhere, false,
                    "GPU limitant mais l'anticrénelage est déjà désactivé : il ne vous coûte rien. Cherchez le " +
                    "levier ailleurs — résolution de rendu, reconstruction (DLSS/FSR), ombres/effets." + Guidance);
            }

            return new AntiAliasingAdvice(AntiAliasingVerdict.CheapAaLookElsewhere, false,
                "GPU limitant : votre anticrénelage est déjà d'une méthode bon marché. Ce n'est pas le gros " +
                "levier de performance — regardez plutôt la résolution de rendu ou la reconstruction (DLSS/FSR) " +
                "avant de sacrifier la netteté des bords." + Guidance);
        }

        return method switch
        {
            AntiAliasingMethod.Off => new AntiAliasingAdvice(AntiAliasingVerdict.OffExpectJaggies, false,
                "Anticrénelage désactivé : netteté et performance maximales, mais des bords crénelés. Si les " +
                "escaliers vous gênent, activez une méthode bon marché (SMAA, ou TAA)." + Guidance),

            AntiAliasingMethod.Fxaa => new AntiAliasingAdvice(AntiAliasingVerdict.FxaaBlursPreferSmaa, true,
                "FXAA actif : il lisse à très bas coût mais floute toute l'image. À coût comparable, SMAA est " +
                "plus net — préférez-le." + Guidance),

            AntiAliasingMethod.Msaa => new AntiAliasingAdvice(AntiAliasingVerdict.MsaaExpensiveConsiderCheaper, false,
                "MSAA actif : en rendu moderne (différé) il est coûteux et rate le crénelage de " +
                "shaders/transparences. Un TAA ou SMAA rend souvent une image aussi bonne pour bien moins cher." +
                Guidance),

            _ => new AntiAliasingAdvice(AntiAliasingVerdict.GoodBalanceKeep, false,
                "Méthode d'anticrénelage équilibrée (SMAA / TAA / DLAA) sans plainte particulière : bon " +
                "compromis netteté/performance, gardez-la. En cas de flou de mouvement avec TAA, ajoutez une " +
                "passe de netteté ou, sur GPU compatible, utilisez DLAA / DLSS-anticrénelage." + Guidance)
        };
    }
}
