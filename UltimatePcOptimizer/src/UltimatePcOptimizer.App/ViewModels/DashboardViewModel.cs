using System.Collections.ObjectModel;
using UltimatePcOptimizer.App.Services;
using UltimatePcOptimizer.Core.Diagnostics;

namespace UltimatePcOptimizer.App.ViewModels;

/// <summary>Display row for a dashboard area card (spec fiche 07).</summary>
public sealed class AreaRow
{
    public required string Name { get; init; }
    public required string StateLabel { get; init; }
    public required string StateBrushKey { get; init; }
    public required int Count { get; init; }
}

/// <summary>
/// Home dashboard (spec fiche 07). Gives an at-a-glance state and routes to the
/// diagnostic. It deliberately shows NO opaque global score (fiche 07/28); it shows
/// the last audit's real counts and per-area statuses, or an invitation to run one.
/// </summary>
public sealed class DashboardViewModel : ViewModelBase
{
    private readonly DiagnosticViewModel _diagnostic;

    public ObservableCollection<AreaRow> Areas { get; } = new();

    public DashboardViewModel(DiagnosticViewModel diagnostic)
    {
        _diagnostic = diagnostic;
        _diagnostic.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(DiagnosticViewModel.HasReport) or nameof(DiagnosticViewModel.Status))
            {
                Raise(nameof(Summary));
                Raise(nameof(HasAudit));
                RefreshAreas();
            }
        };
        GoToDiagnosticCommand = new RelayCommand(() => _diagnostic.RunAuditCommand.Execute(null));
    }

    public bool HasAudit => _diagnostic.Report is not null;

    public string Summary => _diagnostic.Report is { } r
        ? $"Dernier audit : {r.GeneratedAt.LocalDateTime:g} — {r.Findings.Count} constat(s), " +
          $"{r.Recommendations.Count} recommandation(s)."
        : "Aucun audit encore réalisé. Lancez un diagnostic en lecture seule pour commencer.";

    public RelayCommand GoToDiagnosticCommand { get; }

    private void RefreshAreas()
    {
        Areas.Clear();
        if (_diagnostic.Report is not { } report) return;
        foreach (var a in DashboardStatus.From(report))
            Areas.Add(new AreaRow
            {
                Name = a.Name,
                Count = a.FindingCount,
                StateLabel = a.State switch
                {
                    AreaState.Problem => "Problème",
                    AreaState.Attention => "À vérifier",
                    _ => "Sain"
                },
                StateBrushKey = a.State switch
                {
                    AreaState.Problem => "StateError",
                    AreaState.Attention => "StateWarning",
                    _ => "StateHealthy"
                }
            });
    }
}
