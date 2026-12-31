using UltimatePcOptimizer.Core.Abstractions;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Fixed-capacity rolling window of recent samples (spec fiche 91: real-time metrics
/// without alarmism). Pure data structure, unit-tested; the UI binds to Recent.
/// </summary>
public sealed class MetricsHistory
{
    private readonly int _capacity;
    private readonly Queue<MetricSample> _samples;

    public MetricsHistory(int capacity = 120)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        _capacity = capacity;
        _samples = new Queue<MetricSample>(capacity);
    }

    public void Add(MetricSample sample)
    {
        _samples.Enqueue(sample);
        while (_samples.Count > _capacity) _samples.Dequeue();
    }

    public IReadOnlyList<MetricSample> Recent => _samples.ToList();
    public int Count => _samples.Count;

    public double AverageCpu => _samples.Count == 0 ? 0 : _samples.Average(s => s.CpuPercent);
    public double PeakCpu => _samples.Count == 0 ? 0 : _samples.Max(s => s.CpuPercent);
}
