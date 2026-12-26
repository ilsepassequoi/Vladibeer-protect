using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Méthode de suppression du bruit du microphone.</summary>
public enum NoiseSuppressionMethod
{
    /// <summary>Aucune suppression active.</summary>
    Off,
    /// <summary>Méthode légère (RNNoise / Speex) : coût faible.</summary>
    Light,
    /// <summary>Méthode lourde par apprentissage (NVIDIA Broadcast / Krisp) : coût plus élevé.</summary>
    Heavy
}

/// <summary>Verdict sur la suppression du bruit du microphone.</summary>
public enum NoiseSuppressionVerdict
{
    /// <summary>Désactivée : aucun coût ; activation légère possible si bruit de fond.</summary>
    OffNoCost,
    /// <summary>Méthode légère : bon compromis, coût faible.</summary>
    LightGoodBalance,
    /// <summary>Méthode lourde, ressources serrées : envisager plus léger.</summary>
    HeavyCostlyConsiderLighter,
    /// <summary>Méthode lourde, marge disponible : voix la plus propre.</summary>
    HeavyCleanWithHeadroom
}

/// <summary>Bilan de la suppression du bruit du micro + conseil guidé.</summary>
public sealed record NoiseSuppressionAdvice(
    NoiseSuppressionVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la SUPPRESSION DU BRUIT du MICROPHONE à la capture (filtre OBS RNNoise/Speex, ou
/// NVIDIA Broadcast / RTX Voice / Krisp), d'après la méthode active, la tension sur les ressources et le
/// scénario (spec fiche 71 — capture/diffusion + règle de vérité fiche 00). C'est un filtre côté CAPTURE pour
/// l'auditeur (spectateurs, coéquipiers), pas un réglage de performance.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Nettoyer le micro a un COÛT : RNNoise/Speex consomment un peu de CPU ; NVIDIA Broadcast / RTX Voice
/// tournent sur le GPU (cœurs dédiés) — léger côté CPU, mais pris sur le GPU. Sur un système déjà serré, une
/// suppression lourde peut prendre sur le jeu ou l'encodeur.</item>
/// <item>Plus la méthode est « intelligente », plus la voix est propre ET plus elle coûte : choisissez la
/// force selon la marge disponible.</item>
/// <item>Speex est le moins cher mais le plus faible ; RNNoise est un bon compromis léger ; l'apprentissage
/// (Broadcast/Krisp) est le plus propre mais le plus coûteux.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; c'est la QUALITÉ de la voix pour l'auditeur vs
/// un COÛT en ressources, pas la cadence du jeu. Le changement n'est suggéré que pour une méthode lourde quand
/// les ressources sont serrées. Distinct de <see cref="AudioEnhancementsAdvisor"/> (effets de LECTURE) et de
/// <see cref="CommunicationsDuckingAdvisor"/> (mixage du volume). Réglage guidé (filtre OBS / appli NVIDIA
/// Broadcast) ; l'application ne modifie rien.</para>
/// </summary>
public static class MicNoiseSuppressionAdvisor
{
    private const string Guidance =
        " Réglage guidé (filtre du micro dans OBS / appli NVIDIA Broadcast), réversible ; l'application ne " +
        "modifie rien. C'est la qualité de la voix vs un coût en ressources, pas la cadence : aucune promesse " +
        "de FPS.";

    private static string AudienceNote(UsageScenario scenario) =>
        scenario is UsageScenario.Streaming or UsageScenario.Mixed
            ? " En diffusion, un micro propre compte surtout pour les spectateurs."
            : " Hors diffusion, cela ne sert que si des coéquipiers vous entendent ; sinon c'est superflu.";

    public static NoiseSuppressionAdvice Advise(NoiseSuppressionMethod method, bool resourcesTight, UsageScenario scenario)
    {
        switch (method)
        {
            case NoiseSuppressionMethod.Off:
                return new NoiseSuppressionAdvice(NoiseSuppressionVerdict.OffNoCost, false, scenario,
                    "Suppression du bruit désactivée : aucun coût en ressources. Si un bruit de fond gêne vos " +
                    "auditeurs, une méthode légère (RNNoise) suffit généralement — c'est optionnel." +
                    AudienceNote(scenario) + Guidance);

            case NoiseSuppressionMethod.Light:
                return new NoiseSuppressionAdvice(NoiseSuppressionVerdict.LightGoodBalance, false, scenario,
                    "Suppression du bruit légère (RNNoise / Speex) : bon compromis, coût faible sur le CPU. " +
                    "Rien a changer dans la plupart des cas." + AudienceNote(scenario) + Guidance);

            case NoiseSuppressionMethod.Heavy when resourcesTight:
                return new NoiseSuppressionAdvice(NoiseSuppressionVerdict.HeavyCostlyConsiderLighter, true, scenario,
                    "Suppression du bruit lourde (apprentissage : NVIDIA Broadcast / Krisp) avec des ressources " +
                    "déjà serrées : c'est le plus propre mais le plus coûteux (CPU ou GPU selon l'outil), et " +
                    "cela peut prendre sur le jeu ou l'encodeur. Envisagez une méthode plus légère (RNNoise) ou " +
                    "un réglage moins agressif." + AudienceNote(scenario) + Guidance);

            default: // Heavy avec marge
                return new NoiseSuppressionAdvice(NoiseSuppressionVerdict.HeavyCleanWithHeadroom, false, scenario,
                    "Suppression du bruit lourde (apprentissage) avec de la marge : c'est la voix la plus " +
                    "propre et la marge absorbe le coût. Rien a changer si tout reste fluide." +
                    AudienceNote(scenario) + Guidance);
        }
    }
}
