namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le renforcement de netteté de l'image (NIS / RIS / FidelityFX CAS).</summary>
public enum ImageSharpeningVerdict
{
    /// <summary>Actif avec artefacts de sur-accentuation : baisser l'intensité.</summary>
    ReduceOverSharpened,
    /// <summary>Actif sans artefact : bon réglage, à garder (surtout avec reconstruction).</summary>
    EnabledLooksGoodKeep,
    /// <summary>Inactif alors qu'on reconstruit (rendu sous la native) : l'activer pour regagner du piqué.</summary>
    EnableToRecoverUpscaleCrispness,
    /// <summary>Inactif en résolution native : surtout cosmétique, optionnel.</summary>
    OptionalAtNativeCosmetic
}

/// <summary>Bilan du renforcement de netteté + conseil guidé.</summary>
public sealed record ImageSharpeningAdvice(
    ImageSharpeningVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le RENFORCEMENT DE NETTETÉ de l'image au niveau du pilote ou du jeu — NVIDIA Image
/// Sharpening (NIS), AMD Radeon Image Sharpening (RIS), FidelityFX CAS — d'après son activation, le fait de
/// RECONSTRUIRE l'image (rendu sous la native via DLSS/FSR ou mise à l'échelle de rendu) et la présence
/// d'artefacts de sur-accentuation (halos, « ringing », bruit amplifié) (spec fiches 53–62 — réglages
/// graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : c'est un post-traitement qui augmente le PIQUÉ PERÇU. Il est surtout utile pour
/// REGAGNER de la netteté perdue par la RECONSTRUCTION (DLSS/FSR/rendu sous la native) ; en résolution
/// native il est surtout cosmétique. Trop poussé, il crée des halos/du « ringing » et amplifie le bruit et
/// le crénelage. Son coût GPU est minime.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il agit sur le PIQUÉ PERÇU, pas sur la
/// cadence (coût GPU négligeable). Distinct de <see cref="AntiAliasingAdvisor"/> (lissage des bords) et de
/// <see cref="UpscalingAdvisor"/> (reconstruction de résolution), qu'il COMPLÈTE. Réglage guidé (panneau du
/// pilote pour NIS/RIS, ou curseur de netteté FSR/CAS en jeu) et réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class ImageSharpeningAdvisor
{
    private const string Guidance =
        " Réglage guidé (panneau du pilote pour NIS/RIS, ou curseur de netteté en jeu) et réversible ; " +
        "l'application ne modifie rien. Il agit sur le piqué perçu, pas sur la cadence : aucune promesse de FPS.";

    public static ImageSharpeningAdvice Advise(bool sharpeningEnabled, bool upscalingActive, bool overSharpenedArtifacts)
    {
        if (sharpeningEnabled)
        {
            return overSharpenedArtifacts
                ? new ImageSharpeningAdvice(ImageSharpeningVerdict.ReduceOverSharpened, true,
                    "Renforcement de netteté actif avec des artefacts de sur-accentuation (halos / « ringing », " +
                    "bruit et crénelage amplifiés) : baissez l'intensité. « Plus net » n'est pas « mieux » au-delà " +
                    "d'un certain point — visez juste assez pour compenser le flou, sans halo." + Guidance)
                : new ImageSharpeningAdvice(ImageSharpeningVerdict.EnabledLooksGoodKeep, false,
                    "Renforcement de netteté actif et sans artefact visible : bon réglage, gardez-le. Il est " +
                    "particulièrement utile quand vous reconstruisez l'image (DLSS/FSR / rendu sous la native)." +
                    Guidance);
        }

        if (upscalingActive)
        {
            return new ImageSharpeningAdvice(ImageSharpeningVerdict.EnableToRecoverUpscaleCrispness, true,
                "Vous reconstruisez l'image (rendu sous la native via DLSS/FSR ou mise à l'échelle de rendu) " +
                "sans renforcement de netteté : une passe MODÉRÉE regagne du piqué perdu par la reconstruction. " +
                "Activez-la à une intensité moyenne, sans pousser au maximum (halos)." + Guidance);
        }

        return new ImageSharpeningAdvice(ImageSharpeningVerdict.OptionalAtNativeCosmetic, false,
            "Pas de renforcement de netteté et vous rendez en résolution native : c'est surtout cosmétique ici " +
            "(l'image est déjà à pleine résolution). Optionnel selon votre goût ; laissez-le désactivé si vous " +
            "aimez le rendu natif." + Guidance);
    }
}
