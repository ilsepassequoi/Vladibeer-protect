using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AlertEvaluatorTests
{
    private static List<MetricSample> Window(int count, double cpu, double mem) =>
        Enumerable.Range(0, count)
            .Select(i => new MetricSample(DateTimeOffset.UnixEpoch.AddSeconds(i), cpu, mem, 0))
            .ToList();

    [Fact]
    public void Stays_quiet_with_too_few_samples()
        => Assert.Empty(AlertEvaluator.Evaluate(Window(5, 100, 100)));

    [Fact]
    public void Stays_quiet_on_normal_load()
        => Assert.Empty(AlertEvaluator.Evaluate(Window(20, 40, 50)));

    [Fact]
    public void Warns_on_sustained_high_cpu()
    {
        var alerts = AlertEvaluator.Evaluate(Window(20, 95, 50));
        Assert.Contains(alerts, a => a.Message.Contains("CPU"));
    }

    [Fact]
    public void A_single_spike_does_not_warn()
    {
        var w = Window(20, 10, 50);
        w[^1] = w[^1] with { CpuPercent = 100 }; // one spike only
        Assert.DoesNotContain(AlertEvaluator.Evaluate(w), a => a.Message.Contains("CPU"));
    }

    [Fact]
    public void Warns_when_memory_nearly_full()
    {
        var alerts = AlertEvaluator.Evaluate(Window(15, 30, 95));
        Assert.Contains(alerts, a => a.Message.Contains("Mémoire"));
    }
}
