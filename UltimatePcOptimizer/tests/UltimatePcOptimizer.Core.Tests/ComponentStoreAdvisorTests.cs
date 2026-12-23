using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ComponentStoreAdvisorTests
{
    private const long GiB = 1024L * 1024 * 1024;

    [Fact]
    public void Nothing_reclaimable_is_not_needed()
    {
        var a = ComponentStoreAdvisor.Advise(8 * GiB, 0, dismRecommendsCleanup: false);
        Assert.Equal(ComponentStoreVerdict.NotNeeded, a.Verdict);
    }

    [Fact]
    public void Tiny_reclaimable_without_recommendation_is_not_needed()
    {
        var a = ComponentStoreAdvisor.Advise(8 * GiB, 512L * 1024 * 1024, dismRecommendsCleanup: false); // 512 Mio
        Assert.Equal(ComponentStoreVerdict.NotNeeded, a.Verdict);
    }

    [Fact]
    public void Moderate_reclaimable_is_marginal()
    {
        var a = ComponentStoreAdvisor.Advise(10 * GiB, 2 * GiB, dismRecommendsCleanup: false);
        Assert.Equal(ComponentStoreVerdict.Marginal, a.Verdict);
        Assert.Contains("optionnel", a.Advice);
    }

    [Fact]
    public void Large_reclaimable_is_worthwhile()
    {
        var a = ComponentStoreAdvisor.Advise(14 * GiB, 6 * GiB, dismRecommendsCleanup: false);
        Assert.Equal(ComponentStoreVerdict.Worthwhile, a.Verdict);
        Assert.Contains("pertinent", a.Advice);
    }

    [Fact]
    public void Dism_recommendation_makes_even_a_small_amount_worthwhile()
    {
        var a = ComponentStoreAdvisor.Advise(8 * GiB, 1500L * 1024 * 1024, dismRecommendsCleanup: true);
        Assert.Equal(ComponentStoreVerdict.Worthwhile, a.Verdict);
        Assert.Contains("Windows le recommande", a.Advice);
    }

    [Fact]
    public void Worthwhile_and_marginal_state_the_irreversibility_caveat()
    {
        var worth = ComponentStoreAdvisor.Advise(14 * GiB, 6 * GiB, true);
        var marg = ComponentStoreAdvisor.Advise(10 * GiB, 2 * GiB, false);
        Assert.Contains("ne peuvent plus être désinstallées", worth.Advice);
        Assert.Contains("ne peuvent plus être désinstallées", marg.Advice);
        Assert.Contains("ne l'exécute pas encore", worth.Advice);
    }

    [Fact]
    public void Not_needed_does_not_claim_an_action()
    {
        var a = ComponentStoreAdvisor.Advise(8 * GiB, 0, false);
        Assert.DoesNotContain("StartComponentCleanup", a.Advice);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void Negative_sizes_throw(long actual, long reclaimable)
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => ComponentStoreAdvisor.Advise(actual, reclaimable, false));

    [Fact]
    public void Thresholds_are_at_the_documented_boundaries()
    {
        // Juste sous 1 Gio -> non nécessaire ; pile 1 Gio -> marginal ; pile 5 Gio -> pertinent.
        Assert.Equal(ComponentStoreVerdict.NotNeeded,
            ComponentStoreAdvisor.Advise(8 * GiB, ComponentStoreAdvisor.MarginalMinBytes - 1, false).Verdict);
        Assert.Equal(ComponentStoreVerdict.Marginal,
            ComponentStoreAdvisor.Advise(8 * GiB, ComponentStoreAdvisor.MarginalMinBytes, false).Verdict);
        Assert.Equal(ComponentStoreVerdict.Worthwhile,
            ComponentStoreAdvisor.Advise(8 * GiB, ComponentStoreAdvisor.WorthwhileMinBytes, false).Verdict);
    }
}
