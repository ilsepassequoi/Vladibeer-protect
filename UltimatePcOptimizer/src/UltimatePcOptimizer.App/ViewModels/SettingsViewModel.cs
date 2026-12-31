using System.Collections.ObjectModel;
using UltimatePcOptimizer.App.Services;
using UltimatePcOptimizer.Core.Preferences;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class ExclusionRow
{
    public required string RuleId { get; init; }
    public required RelayCommand ReenableCommand { get; init; }
}

/// <summary>
/// Settings page (spec fiche 06 navigation). Lets the user review and clear the
/// recommendations they excluded (fiches 04/12) and shows where local data lives
/// (fiche 11 — local only, no telemetry).
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly IPreferenceStore _prefs;

    public string DataDirectory { get; }
    public ObservableCollection<ExclusionRow> Exclusions { get; } = new();

    private string _status = "";
    public string Status { get => _status; set => Set(ref _status, value); }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand ClearAllCommand { get; }

    public SettingsViewModel(IPreferenceStore prefs, string dataDirectory)
    {
        _prefs = prefs;
        DataDirectory = dataDirectory;
        RefreshCommand = new RelayCommand(RefreshAsync);
        ClearAllCommand = new RelayCommand(ClearAllAsync);
        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        Exclusions.Clear();
        var ids = await _prefs.GetExcludedRuleIdsAsync();
        foreach (var id in ids.OrderBy(x => x, StringComparer.Ordinal))
            Exclusions.Add(new ExclusionRow { RuleId = id, ReenableCommand = new RelayCommand(() => ReenableAsync(id)) });
        Status = Exclusions.Count == 0
            ? "Aucune recommandation exclue. Vos exclusions apparaîtront ici."
            : $"{Exclusions.Count} recommandation(s) exclue(s) du plan.";
    }

    private async Task ReenableAsync(string ruleId)
    {
        await _prefs.SetExcludedAsync(ruleId, false);
        await RefreshAsync();
    }

    private async Task ClearAllAsync()
    {
        await _prefs.ClearAllExclusionsAsync();
        await RefreshAsync();
        Status = "Toutes les exclusions ont été réactivées.";
    }
}
