using System.Collections.ObjectModel;
using UltimatePcOptimizer.App.Services;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class GpuCard
{
    public required string Model { get; init; }
    public required string Vendor { get; init; }
    public required string Driver { get; init; }
    public required bool IsNvidia { get; init; }
}

/// <summary>
/// NVIDIA page (spec fiche 53). Read-only: shows detected GPUs and states CLEARLY which
/// NVIDIA features are available vs. still pending. It never claims an unimplemented
/// feature works (fiche 00) — per-application profiles, Reflex and GPU power management
/// need the NVIDIA API (NVAPI) and the real GPU, which this environment cannot provide.
/// </summary>
public sealed class NvidiaViewModel : ViewModelBase
{
    private readonly DiagnosticViewModel _diagnostic;

    public ObservableCollection<GpuCard> Gpus { get; } = new();

    private string _status = "";
    public string Status { get => _status; set => Set(ref _status, value); }

    public string Availability =>
        "Disponible : détection du GPU et du pilote, alerte de pilote ancien. " +
        "À venir (nécessite l'API NVIDIA/NVAPI) : profils par application, mode faible latence / Reflex, " +
        "gestion de l'alimentation GPU, réglages d'image. Ces fonctions ne sont pas présentées comme " +
        "actives tant qu'elles ne sont pas implémentées et testées sur une vraie carte.";

    public RelayCommand RefreshCommand { get; }

    public NvidiaViewModel(DiagnosticViewModel diagnostic)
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
        Gpus.Clear();
        var report = _diagnostic.Report;
        if (report is null)
        {
            Status = "Lancez un diagnostic pour détecter vos cartes graphiques.";
            return;
        }

        foreach (var g in report.Inventory.Gpus)
            Gpus.Add(new GpuCard
            {
                Model = g.Model.IsAvailable ? g.Model.Value! : "GPU inconnu",
                Vendor = g.Manufacturer.IsAvailable ? g.Manufacturer.Value! : "fabricant inconnu",
                Driver = g.DriverVersion.IsAvailable ? "pilote " + g.DriverVersion.Value : "pilote inconnu",
                IsNvidia = g.IsNvidia,
            });

        var nvidia = Gpus.Count(c => c.IsNvidia);
        Status = nvidia > 0
            ? $"{nvidia} GPU NVIDIA détecté(s)."
            : "Aucun GPU NVIDIA détecté ; les fonctions NVIDIA resteront indisponibles.";
    }
}
