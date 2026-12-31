using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur AMD Radeon Anti-Lag (réducteur de latence du pilote AMD).</summary>
public enum AntiLagVerdict
{
    /// <summary>GPU non AMD : non applicable (voir le conseil Reflex côté NVIDIA).</summary>
    NotAmdGpu,
    /// <summary>AMD mais non limité par le GPU : Anti-Lag n'agit quasiment pas.</summary>
    NotGpuBoundLimited,
    /// <summary>AMD, limité par le GPU, désactivé : activation à envisager.</summary>
    GpuBoundOffConsiderEnable,
    /// <summary>AMD, limité par le GPU, activé : choix raisonnable.</summary>
    EnabledReasonable
}

/// <summary>Bilan d'AMD Radeon Anti-Lag + conseil guidé.</summary>
public sealed record AntiLagAdvice(
    AntiLagVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur AMD RADEON ANTI-LAG — le réducteur de latence du pilote AMD, qui limite la file
/// d'attente de rendu pour raccourcir la latence du clic à l'image quand le GPU est le goulot (spec fiche
/// 53/56 — latence + règle de vérité fiche 00). C'est le pendant AMD du conseil NVIDIA : <c>NvidiaReflexAdvisorRule</c>
/// couvre Reflex + « Mode faible latence » côté NVIDIA ; ici on comble le cas AMD.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Anti-Lag ne raccourcit la latence que lorsque le GPU est le GOULOT (file de rendu pleine). Si le jeu
/// est limité par le CPU ou déjà plafonné sous la saturation GPU, il n'agit quasiment pas.</item>
/// <item>Il ne garantit pas plus d'images — c'est un gain de latence, pas de cadence, et sans chiffre promis.</item>
/// <item>Attention à l'HISTORIQUE d'« Anti-Lag+ » (injection dans le jeu) : fin 2023 il a déclenché des
/// bannissements anti-triche (VAC/EAC) et a été retiré, puis repensé en « Anti-Lag 2 » intégré au jeu. En
/// anti-triche, préférez l'Anti-Lag STANDARD du pilote ou l'Anti-Lag 2 proposé PAR le jeu ; évitez l'ancien
/// Anti-Lag+.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; cadré en latence, jamais en nombre d'images.
/// Le changement n'est suggéré que sur GPU AMD, limité par le GPU et Anti-Lag désactivé. Un GPU non AMD donne
/// une réponse franche (renvoi au conseil NVIDIA). Réglage guidé (logiciel AMD Adrenalin ou options du jeu,
/// réversible) ; l'application ne modifie rien. Le scénario n'ajuste que la formulation.</para>
/// </summary>
public static class AmdAntiLagAdvisor
{
    private const string AntiLagPlusCaveat =
        " En jeu anti-triche, préférez l'Anti-Lag STANDARD du pilote ou l'« Anti-Lag 2 » intégré au jeu, et " +
        "évitez l'ancien « Anti-Lag+ » (il a déjà déclenché des bannissements anti-triche).";

    private const string Guidance =
        " Réglage guidé (AMD Adrenalin ou options du jeu), réversible ; l'application ne modifie rien. Cadré en " +
        "latence, jamais en nombre d'images : aucune promesse de FPS.";

    public static AntiLagAdvice Advise(bool amdGpu, bool gpuBound, bool antiLagEnabled, UsageScenario scenario)
    {
        if (!amdGpu)
        {
            return new AntiLagAdvice(AntiLagVerdict.NotAmdGpu, false, scenario,
                "AMD Radeon Anti-Lag ne s'applique qu'aux GPU AMD. Sur un GPU NVIDIA, reportez-vous au conseil " +
                "Reflex / « Mode faible latence »." + Guidance);
        }

        if (!gpuBound)
        {
            return new AntiLagAdvice(AntiLagVerdict.NotGpuBoundLimited, false, scenario,
                "GPU AMD mais le jeu n'est pas limité par le GPU (plutôt CPU-bound ou déjà plafonné sous la " +
                "saturation GPU) : Anti-Lag n'agit quasiment pas ici. Traitez d'abord le goulot CPU ou le " +
                "plafond d'images." + AntiLagPlusCaveat + Guidance);
        }

        if (!antiLagEnabled)
        {
            string competitiveNote = scenario is UsageScenario.Competitive or UsageScenario.Mixed
                ? " En compétition, ce gain de latence est particulièrement utile."
                : string.Empty;

            return new AntiLagAdvice(AntiLagVerdict.GpuBoundOffConsiderEnable, true, scenario,
                "GPU AMD limité par le GPU et Anti-Lag désactivé : l'activer limite la file de rendu et " +
                "raccourcit la latence du clic à l'image (sans garantir plus d'images)." + competitiveNote +
                AntiLagPlusCaveat + Guidance);
        }

        return new AntiLagAdvice(AntiLagVerdict.EnabledReasonable, false, scenario,
            "GPU AMD limité par le GPU et Anti-Lag activé : c'est un choix raisonnable pour la latence." +
            AntiLagPlusCaveat + Guidance);
    }
}
