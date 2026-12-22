using System.Collections.ObjectModel;
using UltimatePcOptimizer.App.Services;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class WindowsTweakRow
{
    public required string Title { get; init; }
    public required string Effect { get; init; }
    public required string Meta { get; init; }
}

/// <summary>
/// Windows page (spec fiche 06 + 29/34–38). Read-only consolidation of the Windows-domain
/// recommendations from the last audit (Game Mode, HAGS, visual effects, power plan,
/// background apps, privacy) and the recoverable temp space. Changes are applied from the
/// Diagnostic page, where each one is validated and backed up first.
/// </summary>
public sealed class WindowsViewModel : ViewModelBase
{
    private readonly DiagnosticViewModel _diagnostic;

    public ObservableCollection<WindowsTweakRow> Tweaks { get; } = new();

    private string _status = "";
    public string Status { get => _status; set => Set(ref _status, value); }

    private string _cleanup = "";
    public string Cleanup { get => _cleanup; set => Set(ref _cleanup, value); }

    public RelayCommand RefreshCommand { get; }

    public WindowsViewModel(DiagnosticViewModel diagnostic)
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
        Tweaks.Clear();
        var report = _diagnostic.Report;
        if (report is null)
        {
            Status = "Lancez un diagnostic pour voir les réglages Windows proposés.";
            Cleanup = "";
            return;
        }

        foreach (var r in report.Recommendations.Where(r => r.RuleId.StartsWith("WIN.", System.StringComparison.Ordinal)))
            Tweaks.Add(new WindowsTweakRow
            {
                Title = r.Title,
                Effect = r.ExpectedEffect,
                Meta = $"Risque : {r.Risk}"
                    + (r.RequiresElevation ? " · UAC" : "")
                    + (r.RequiresReboot ? " · redémarrage" : "")
                    + (r.Change is null ? " · procédure guidée" : " · réversible"),
            });

        var recoverable = report.Inventory.Cleanup.RecoverableBytes / (1024.0 * 1024 * 1024);
        Cleanup = recoverable > 0.01
            ? $"Nettoyage : ~{recoverable:F1} Gio de fichiers temporaires récupérables en sécurité."
            : "Nettoyage : peu ou pas d'espace temporaire récupérable.";

        Status = Tweaks.Count == 0
            ? "Aucun réglage Windows à proposer pour ce profil (ou déjà optimal)."
            : $"{Tweaks.Count} réglage(s) Windows proposé(s). Application depuis la page Diagnostic.";
    }
}
