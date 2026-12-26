using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la capture continue en arrière-plan (relecture instantanée du pilote GPU).</summary>
public enum InstantReplayVerdict
{
    /// <summary>Désactivée : aucun tampon en fond, aucun surcoût.</summary>
    DisabledNoOverhead,
    /// <summary>Activée et les clips sont utilisés : compromis juste.</summary>
    EnabledAndUsedReasonable,
    /// <summary>Activée, clips inutilisés, compétition/mixte : envisager de couper.</summary>
    EnabledUnusedCompetitiveConsiderOff,
    /// <summary>Activée, clips inutilisés, hors compétition : optionnel.</summary>
    EnabledUnusedOptionalOff
}

/// <summary>Bilan de la relecture instantanée + conseil guidé.</summary>
public sealed record InstantReplayAdvice(
    InstantReplayVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la RELECTURE INSTANTANÉE du pilote GPU (NVIDIA ShadowPlay « Instant Replay », AMD
/// ReLive) — une capture CONTINUE en arrière-plan qui garde un tampon glissant des dernières minutes — d'après
/// son activation et l'usage ou non des clips, selon le scénario (spec fiche 68 — overlays/capture + règle de
/// vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le tampon glissant tourne en permanence et coûte un PETIT surcoût constant (GPU/CPU/disque). Ce n'est
/// pas un gros levier, mais c'est une tâche de fond.</item>
/// <item>Si vous capturez réellement des clips, ce surcoût est un compromis juste : à garder.</item>
/// <item>Si vous ne vous en servez jamais, le couper supprime une tâche de fond inutile — utile surtout en
/// compétition, optionnel ailleurs.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le surcoût est PETIT et le sujet est le retrait
/// d'une tâche de fond inutile, pas un gain de cadence. Le changement n'est suggéré que si la relecture est
/// active, inutilisée ET en contexte compétitif/mixte. Distinct du Game DVR de WINDOWS (<c>GameDvrRule</c>,
/// Xbox Game Bar) et de <see cref="OverlayConflictAdvisor"/> (conflits d'INJECTION d'overlay). Réglage guidé
/// (appli du pilote : NVIDIA App / GeForce Experience, AMD Adrenalin) ; l'application ne modifie rien.</para>
/// </summary>
public static class InstantReplayAdvisor
{
    private const string Guidance =
        " Réglage guidé (appli du pilote : NVIDIA App / GeForce Experience, AMD Adrenalin), réversible ; " +
        "l'application ne modifie rien. Le surcoût est petit, le sujet est une tâche de fond, pas la cadence : " +
        "aucune promesse de FPS.";

    public static InstantReplayAdvice Advise(bool instantReplayEnabled, bool usesClips, UsageScenario scenario)
    {
        if (!instantReplayEnabled)
        {
            return new InstantReplayAdvice(InstantReplayVerdict.DisabledNoOverhead, false, scenario,
                "Relecture instantanée désactivée : aucun tampon de capture ne tourne en fond, aucun surcoût. " +
                "Ne l'activez que si vous voulez capturer des clips." + Guidance);
        }

        if (usesClips)
        {
            return new InstantReplayAdvice(InstantReplayVerdict.EnabledAndUsedReasonable, false, scenario,
                "Relecture instantanée active et vous capturez des clips : le petit surcoût constant du tampon " +
                "glissant est un compromis juste. À garder (au besoin, réduisez la durée/qualité du tampon)." +
                Guidance);
        }

        bool competitive = scenario is UsageScenario.Competitive or UsageScenario.Mixed;
        if (competitive)
        {
            return new InstantReplayAdvice(InstantReplayVerdict.EnabledUnusedCompetitiveConsiderOff, true, scenario,
                "Relecture instantanée active mais clips inutilisés, en contexte compétitif : un tampon " +
                "glissant tourne en permanence pour rien. Le couper supprime une tâche de fond inutile (petit " +
                "surcoût GPU/CPU/disque en moins)." + Guidance);
        }

        return new InstantReplayAdvice(InstantReplayVerdict.EnabledUnusedOptionalOff, false, scenario,
            "Relecture instantanée active sans usage des clips : le surcoût est petit, donc la couper est " +
            "optionnel — faites-le si vous ne vous en servez jamais, sinon c'est sans conséquence notable." +
            Guidance);
    }
}
