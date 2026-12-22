using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using UltimatePcOptimizer.App.Services;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Preferences;
using UltimatePcOptimizer.Core.Reporting;
using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed record ScenarioOption(string Label, UsageScenario Value);

/// <summary>Display row for a finding (keeps the View free of Core types).</summary>
public sealed class FindingRow
{
    public required string Status { get; init; }
    public required string StatusBrushKey { get; init; }
    public required string Title { get; init; }
    public required string Explanation { get; init; }
    public required string Sources { get; init; }
}

/// <summary>Display row for a recommendation, with its approval state.</summary>
public sealed class RecommendationRow : ViewModelBase
{
    public required Recommendation Model { get; init; }
    public string Title => Model.Title;
    public string Explanation => Model.Explanation;
    public string ExpectedEffect => Model.ExpectedEffect;
    public string Risk => $"Risque : {Model.Risk}"
        + (Model.RequiresElevation ? " · UAC" : "")
        + (Model.RequiresReboot ? " · redémarrage" : "");
    public string Mode => Model.Change is null ? "Procédure guidée" : "Automatique · réversible";
    public string Rollback => "Retour arrière : " + Model.RollbackPlan;

    /// <summary>Called when the user excludes/includes this recommendation, to persist it.</summary>
    public Func<string, bool, Task>? PersistExclusion { get; init; }

    private bool _accepted;
    public bool Accepted { get => _accepted; set { if (Set(ref _accepted, value)) Model.Decision = value ? PlanDecision.Accepted : PlanDecision.Proposed; } }

    private bool _excluded;
    public bool Excluded
    {
        get => _excluded;
        set
        {
            if (!Set(ref _excluded, value)) return;
            Model.Decision = value ? PlanDecision.Excluded : PlanDecision.Proposed;
            if (value) Accepted = false;          // excluded items are not applied
            Raise(nameof(CanAccept));
            _ = PersistExclusion?.Invoke(Model.RuleId, value);
        }
    }

    /// <summary>An excluded recommendation cannot also be accepted (fiche 12).</summary>
    public bool CanAccept => !Excluded;

    private string _result = "";
    public string Result { get => _result; set => Set(ref _result, value); }
}

/// <summary>
/// The Diagnostic page (spec fiche 04 / 18 / 28): runs a read-only audit, shows the
/// prioritised findings and the plan the user must approve before anything is applied.
/// </summary>
public sealed class DiagnosticViewModel : ViewModelBase
{
    private readonly AuditService _audit;
    private readonly IChangeExecutor _executor;
    private readonly string _dataDir;
    private readonly ISystemRestore? _restore;
    private readonly JsonAuditHistoryStore? _history;
    private readonly IPreferenceStore? _prefs;

    public ObservableCollection<FindingRow> Findings { get; } = new();
    public ObservableCollection<RecommendationRow> Recommendations { get; } = new();
    public ObservableCollection<string> CollectionNotes { get; } = new();

    public IReadOnlyList<ScenarioOption> Scenarios { get; } = new[]
    {
        new ScenarioOption("Usage général", UsageScenario.General),
        new ScenarioOption("Compétition", UsageScenario.Competitive),
        new ScenarioOption("Streaming", UsageScenario.Streaming),
        new ScenarioOption("Mixte (jeu + live)", UsageScenario.Mixed),
    };

    private ScenarioOption _selectedScenario;
    public ScenarioOption SelectedScenario { get => _selectedScenario; set => Set(ref _selectedScenario, value); }

    private string _status = "Prêt. L'audit est en lecture seule : aucun paramètre ne sera modifié.";
    public string Status { get => _status; set => Set(ref _status, value); }

    private string _comparison = "";
    public string Comparison { get => _comparison; set => Set(ref _comparison, value); }

    private string _planSummary = "";
    public string PlanSummary { get => _planSummary; set => Set(ref _planSummary, value); }

    private bool _busy;
    public bool Busy { get => _busy; set { if (Set(ref _busy, value)) { RunAuditCommand.RaiseCanExecuteChanged(); } Raise(nameof(HasReport)); } }

    public bool HasReport => Report is not null && !Busy;
    public AuditReport? Report { get; private set; }

    public RelayCommand RunAuditCommand { get; }
    public RelayCommand ExportReportCommand { get; }
    public RelayCommand ApplyAcceptedCommand { get; }

    public DiagnosticViewModel(AuditService audit, IChangeExecutor executor, string dataDir,
        ISystemRestore? restore = null, JsonAuditHistoryStore? history = null, IPreferenceStore? prefs = null)
    {
        _audit = audit;
        _executor = executor;
        _dataDir = dataDir;
        _restore = restore;
        _history = history;
        _prefs = prefs;
        _selectedScenario = Scenarios[1]; // Competitive by default for this product

        RunAuditCommand = new RelayCommand(RunAuditAsync, () => !Busy);
        ExportReportCommand = new RelayCommand(ExportReport, () => HasReport);
        ApplyAcceptedCommand = new RelayCommand(ApplyAcceptedAsync, () => HasReport);
    }

    private async Task RunAuditAsync()
    {
        Busy = true;
        Findings.Clear(); Recommendations.Clear(); CollectionNotes.Clear();
        var progress = new Progress<string>(msg => Status = "Analyse : " + msg);
        try
        {
            var excluded = _prefs is null
                ? null
                : await _prefs.GetExcludedRuleIdsAsync();
            var report = await _audit.RunAsync(SelectedScenario.Value, progress, excluded);
            Report = report;

            foreach (var f in report.OrderedFindings)
                Findings.Add(new FindingRow
                {
                    Status = StatusLabel(f.Status),
                    StatusBrushKey = StatusBrush(f.Status),
                    Title = f.Title,
                    Explanation = f.Explanation,
                    Sources = "Sources : " + string.Join(", ", f.EvidenceSources),
                });

            foreach (var r in report.OrderedRecommendations)
            {
                var row = new RecommendationRow
                {
                    Model = r,
                    PersistExclusion = _prefs is null
                        ? null
                        : (ruleId, isExcluded) => _prefs.SetExcludedAsync(ruleId, isExcluded),
                };
                // Reflect a persisted exclusion applied by the audit (fiche 12).
                if (r.Decision == PlanDecision.Excluded) row.Excluded = true;
                Recommendations.Add(row);
            }

            foreach (var note in report.Inventory.CollectionNotes)
                CollectionNotes.Add(note);

            Status = $"Audit terminé : {Findings.Count} constat(s), {Recommendations.Count} recommandation(s). " +
                     "Aucun changement appliqué.";
            PlanSummary = report.Recommendations.Count > 0
                ? UltimatePcOptimizer.Core.Diagnostics.PlanSummary.From(report).OneLine
                : "";

            await SaveAndCompareAsync(report);
        }
        catch (Exception ex)
        {
            Status = "Échec de l'audit : " + ex.Message;
        }
        finally
        {
            Busy = false;
            ExportReportCommand.RaiseCanExecuteChanged();
            ApplyAcceptedCommand.RaiseCanExecuteChanged();
        }
    }

    private async Task SaveAndCompareAsync(AuditReport report)
    {
        if (_history is null) return;
        try
        {
            var summary = AuditSummary.From(report);
            var previous = await _history.GetPreviousAsync(summary.AuditId);
            await _history.SaveAsync(summary);

            if (previous is null)
            {
                Comparison = "Premier audit enregistré : un prochain audit pourra être comparé à celui-ci.";
                return;
            }

            var cmp = AuditComparer.Compare(previous, summary);
            var differentProfile =
                !string.IsNullOrEmpty(previous.ScenarioLabel) &&
                !string.IsNullOrEmpty(summary.ScenarioLabel) &&
                previous.ScenarioLabel != summary.ScenarioLabel;
            Comparison =
                $"Depuis l'audit du {previous.GeneratedAt.LocalDateTime:g} : " +
                $"{cmp.Resolved.Count} constat(s) résolu(s), {cmp.New.Count} nouveau(x), " +
                $"{cmp.StillPresent.Count} inchangé(s). " +
                (differentProfile
                    ? $"⚠ Profils différents ({previous.ScenarioLabel} → {summary.ScenarioLabel}) : comparaison peu fiable (fiche 03). "
                    : "") +
                "(Comparaison des constats, pas une preuve de gain de FPS — fiche 03.)";
        }
        catch (Exception ex)
        {
            Comparison = "Historique indisponible : " + ex.Message;
        }
    }

    private void ExportReport()
    {
        if (Report is null) return;
        var path = Path.Combine(_dataDir, $"rapport-audit-{Report.AuditId:N}.html");
        File.WriteAllText(path, HtmlReportWriter.Render(Report));
        // Also write a Markdown copy, handy for pasting into a forum / issue (fiche 98).
        var mdPath = Path.Combine(_dataDir, $"rapport-audit-{Report.AuditId:N}.md");
        File.WriteAllText(mdPath, MarkdownReportWriter.Render(Report));
        Status = "Rapport exporté (HTML + Markdown) : " + path;
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { /* ignore */ }
    }

    private async Task ApplyAcceptedAsync()
    {
        var accepted = Recommendations.Where(r => r.Accepted).ToList();
        if (accepted.Count == 0) { Status = "Aucune recommandation sélectionnée."; return; }

        // Spec fiche 100: create a system restore point before a batch of changes.
        if (_restore is not null && accepted.Any(r => r.Model.Change is not null))
        {
            Status = "Création d'un point de restauration système…";
            var rp = await _restore.CreateAsync("Ultimate PC Optimizer — avant optimisation");
            Status = rp.Message;
        }

        int applied = 0;
        foreach (var row in accepted)
        {
            var result = await _executor.ApplyAsync(row.Model);
            var category = ErrorClassifier.FromOutcome(result.Outcome);
            row.Result = category == ErrorCategory.None
                ? result.Message
                : $"[{ErrorClassifier.Label(category)}] {result.Message}";
            if (result.Outcome is ChangeOutcome.Applied or ChangeOutcome.AlreadyAtDesiredValue) applied++;
        }
        Status = $"{applied}/{accepted.Count} changement(s) appliqué(s). Chaque modification est sauvegardée et réversible.";
    }

    private static string StatusLabel(FindingStatus s) => s switch
    {
        FindingStatus.Confirmed => "Confirmé",
        FindingStatus.Probable => "Probable",
        FindingStatus.ToVerify => "À vérifier",
        _ => "Normal"
    };

    private static string StatusBrush(FindingStatus s) => s switch
    {
        FindingStatus.Confirmed => "StateError",
        FindingStatus.Probable => "StateWarning",
        FindingStatus.ToVerify => "StatePending",
        _ => "StateHealthy"
    };
}
