using System.Windows.Threading;
using UltimatePcOptimizer.App.Services;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Diagnostics;

namespace UltimatePcOptimizer.App.ViewModels;

/// <summary>
/// Real-time monitoring (spec fiche 91): samples CPU and memory on a 1 s timer into a
/// rolling window, without alarmism and without a decorative gauge. Start/stop only.
/// </summary>
public sealed class MonitoringViewModel : ViewModelBase
{
    private readonly IMetricsSampler _sampler;
    private readonly MetricsHistory _history = new(capacity: 120);
    private readonly DispatcherTimer _timer;

    public MonitoringViewModel(IMetricsSampler sampler)
    {
        _sampler = sampler;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Tick();
        StartCommand = new RelayCommand(Start, () => !Running);
        StopCommand = new RelayCommand(Stop, () => Running);
    }

    private bool _running;
    public bool Running
    {
        get => _running;
        private set { if (Set(ref _running, value)) { StartCommand.RaiseCanExecuteChanged(); StopCommand.RaiseCanExecuteChanged(); } }
    }

    private double _cpu, _mem, _avgCpu, _peakCpu;
    public double Cpu { get => _cpu; private set => Set(ref _cpu, value); }
    public double Mem { get => _mem; private set => Set(ref _mem, value); }
    public double AvgCpu { get => _avgCpu; private set => Set(ref _avgCpu, value); }
    public double PeakCpu { get => _peakCpu; private set => Set(ref _peakCpu, value); }

    private string _status = "Arrêté. Démarrez le monitoring pour échantillonner CPU et mémoire.";
    public string Status { get => _status; private set => Set(ref _status, value); }

    public System.Collections.ObjectModel.ObservableCollection<string> Alerts { get; } = new();

    public RelayCommand StartCommand { get; }
    public RelayCommand StopCommand { get; }

    private void Start()
    {
        _sampler.Sample();  // prime the delta so the first displayed CPU% is meaningful
        _timer.Start();
        Running = true;
        Status = "Monitoring en cours (échantillon toutes les secondes).";
    }

    private void Stop()
    {
        _timer.Stop();
        Running = false;
        Status = $"Arrêté. Moyenne CPU {AvgCpu:F0} % · pic {PeakCpu:F0} % sur {_history.Count} échantillon(s).";
    }

    private void Tick()
    {
        var s = _sampler.Sample();
        _history.Add(s);
        Cpu = s.CpuPercent;
        Mem = s.MemoryUsedPercent;
        AvgCpu = Math.Round(_history.AverageCpu, 0);
        PeakCpu = Math.Round(_history.PeakCpu, 0);

        Alerts.Clear();
        foreach (var a in AlertEvaluator.Evaluate(_history.Recent))
            Alerts.Add(a.Message);
    }
}
