using System.Collections.ObjectModel;
using UltimatePcOptimizer.App.Services;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class ProcessRow
{
    public required string Name { get; init; }
    public required string Cpu { get; init; }
    public required string Memory { get; init; }
}

public sealed class ServiceRow
{
    public required string Display { get; init; }
    public required string Detail { get; init; }
}

/// <summary>
/// Hardware / processes / services page (spec fiches 25/26). Reads from the latest
/// audit (shared with the Diagnostic page) and lists the heaviest processes and the
/// service inventory. Read-only: it never kills a process or disables a service.
/// </summary>
public sealed class HardwareViewModel : ViewModelBase
{
    private readonly DiagnosticViewModel _diagnostic;

    public ObservableCollection<ProcessRow> Processes { get; } = new();
    public ObservableCollection<ServiceRow> Services { get; } = new();
    public ObservableCollection<string> Games { get; } = new();

    private string _status = "";
    public string Status { get => _status; set => Set(ref _status, value); }

    public RelayCommand RefreshCommand { get; }

    public HardwareViewModel(DiagnosticViewModel diagnostic)
    {
        _diagnostic = diagnostic;
        _diagnostic.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DiagnosticViewModel.HasReport)) Load();
        };
        RefreshCommand = new RelayCommand(() => _diagnostic.RunAuditCommand.Execute(null));
        Load();
    }

    private void Load()
    {
        Processes.Clear(); Services.Clear(); Games.Clear();
        var report = _diagnostic.Report;
        if (report is null)
        {
            Status = "Lancez un diagnostic pour peupler les processus et services.";
            return;
        }

        foreach (var g in report.Inventory.DetectedGames)
            Games.Add($"{g.Name} — {g.DetectedVia}");

        foreach (var p in report.Inventory.TopProcesses)
            Processes.Add(new ProcessRow
            {
                Name = p.Name,
                Cpu = $"{p.CpuPercent:F0} %",
                Memory = $"{p.WorkingSetBytes / (1024 * 1024):N0} Mo",
            });

        foreach (var s in report.Inventory.Services)
            Services.Add(new ServiceRow
            {
                Display = s.DisplayName,
                Detail = $"{s.Status} · démarrage {s.StartType} · {s.Owner}",
            });

        Status = $"{Processes.Count} processus (par mémoire) · {Services.Count} service(s).";
    }
}
