using UltimatePcOptimizer.Core.Rules.Catalog;

namespace UltimatePcOptimizer.Core.Rules;

/// <summary>
/// The default set of shipped rules. Adding a rule here is the only step needed to
/// include it in audits; the engine orders and runs them deterministically.
/// Each rule is independently unit-tested (spec fiche 12/103).
/// </summary>
public static class RuleCatalog
{
    public static IReadOnlyList<IOptimizationRule> Default() => new IOptimizationRule[]
    {
        // Reversible Windows tuning (conditional on current state)
        new GameModeRule(),
        new HagsRule(),
        new VisualEffectsRule(),
        new PowerPlanRule(),
        new BackgroundAppsRule(),
        new PrivacyRule(),
        new AppLaunchTrackingRule(),
        new GameDvrRule(),
        // Read-only findings
        new DisplayRefreshRule(),
        new SmartHealthRule(),
        new TrimStatusRule(),
        new StorageMediaRule(),
        new MemoryPressureRule(),
        new MemoryChannelRule(),
        new NvidiaPresenceRule(),
        new NvidiaReflexAdvisorRule(),
        new NvidiaPowerModeRule(),
        new GpuDriverAgeRule(),
        new GenericGpuDriverRule(),
        new StartupLoadRule(),
        new GameDetectionRule(),
        new GameProfileRule(),
        new GameRenderModeRule(),
        new FpsCapAdvisorRule(),
        new CleanupRule(),
        new StreamingDetectionRule(),
        new EncoderAdvisorRule(),
        new ServicePolicyRule(),
    };
}
