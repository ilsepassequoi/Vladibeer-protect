using UltimatePcOptimizer.App.Services;

namespace UltimatePcOptimizer.App.ViewModels;

/// <summary>
/// Home dashboard (spec fiche 07). Gives an at-a-glance state and routes to the
/// diagnostic. It deliberately shows NO opaque global score (fiche 07/28); it shows
/// the last audit's real counts, or an invitation to run one.
/// </summary>
public sealed class DashboardViewModel : ViewModelBase
{
    private readonly DiagnosticViewModel _diagnostic;

    public DashboardViewModel(DiagnosticViewModel diagnostic)
    {
        _diagnostic = diagnostic;
        _diagnostic.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(DiagnosticViewModel.HasReport) or nameof(DiagnosticViewModel.Status))
            {
                Raise(nameof(Summary));
                Raise(nameof(HasAudit));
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
}
