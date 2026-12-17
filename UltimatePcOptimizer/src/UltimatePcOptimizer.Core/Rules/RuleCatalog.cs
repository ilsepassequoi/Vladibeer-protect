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
        new GameModeRule(),
        new DisplayRefreshRule(),
        new SmartHealthRule(),
        new MemoryPressureRule(),
        new NvidiaPresenceRule(),
    };
}
