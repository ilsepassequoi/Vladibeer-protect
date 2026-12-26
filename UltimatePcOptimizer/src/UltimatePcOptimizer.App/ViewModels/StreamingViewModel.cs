using System.Collections.ObjectModel;
using UltimatePcOptimizer.App.Services;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class StreamingCard
{
    public required string Name { get; init; }
    public required string ConfigState { get; init; }
    public required string DetectedVia { get; init; }
}

/// <summary>
/// Streaming page (spec fiches 06/71). Read-only view of detected broadcast software
/// and the streaming advice available from the last audit (e.g. hardware encoder). It
/// never edits OBS profiles or scenes; advice is applied from the Diagnostic page.
/// </summary>
public sealed class StreamingViewModel : ViewModelBase
{
    private readonly DiagnosticViewModel _diagnostic;

    public ObservableCollection<StreamingCard> Tools { get; } = new();
    public ObservableCollection<string> Advice { get; } = new();

    private string _status = "";
    public string Status { get => _status; set => Set(ref _status, value); }

    public RelayCommand RefreshCommand { get; }

    public StreamingViewModel(DiagnosticViewModel diagnostic)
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
        Tools.Clear(); Advice.Clear();
        var report = _diagnostic.Report;
        if (report is null)
        {
            Status = "Lancez un diagnostic (profil Streaming ou Mixte) pour détecter vos logiciels de diffusion.";
            return;
        }

        foreach (var t in report.Inventory.StreamingTools)
            Tools.Add(new StreamingCard
            {
                Name = t.Name,
                ConfigState = t.ConfigPresent ? "configuration détectée" : "aucune configuration détectée",
                DetectedVia = t.DetectedVia,
            });

        foreach (var r in report.Recommendations.Where(r => r.RuleId.StartsWith("STREAM.", System.StringComparison.Ordinal)))
            Advice.Add("• " + r.Title + " — " + r.ExpectedEffect);

        Status = Tools.Count == 0
            ? "Aucun logiciel de streaming connu détecté."
            : $"{Tools.Count} logiciel(s) de streaming détecté(s). Les conseils s'appliquent depuis la page Diagnostic.";
    }
}
