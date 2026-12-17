using System.Collections.ObjectModel;
using System.IO;
using UltimatePcOptimizer.App.Services;
using UltimatePcOptimizer.Core.Backup;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class BackupRow
{
    public required string Token { get; init; }
    public required string Summary { get; init; }
}

/// <summary>
/// Backups / history page (spec fiche 99/101). Lists captured prior states so the
/// user can review and selectively restore. Loading is async and never blocks.
/// </summary>
public sealed class BackupsViewModel : ViewModelBase
{
    private readonly IBackupStore _store;
    public ObservableCollection<BackupRow> Entries { get; } = new();

    private string _status = "Chaque changement appliqué est sauvegardé ici avant exécution.";
    public string Status { get => _status; set => Set(ref _status, value); }

    public RelayCommand RefreshCommand { get; }

    public BackupsViewModel(IBackupStore store)
    {
        _store = store;
        RefreshCommand = new RelayCommand(RefreshAsync);
        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        Entries.Clear();
        var all = await _store.ListAsync();
        foreach (var e in all)
            Entries.Add(new BackupRow
            {
                Token = $"{e.CapturedAt.UtcDateTime:yyyyMMddTHHmmssfff}_{Sanitize(e.BackupKey)}.json",
                Summary = $"{e.CapturedAt.LocalDateTime:g} · {e.RuleId} · {e.BackupKey} : " +
                          $"« {e.PriorValue ?? "(absent)"} » → « {e.AppliedValue} »",
            });
        Status = Entries.Count == 0
            ? "Aucune sauvegarde pour l'instant (aucun changement n'a encore été appliqué)."
            : $"{Entries.Count} sauvegarde(s). Une restauration sélective rétablit une seule modification.";
    }

    private static string Sanitize(string key)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(key.Select(c => invalid.Contains(c) || c is '\\' or '/' ? '_' : c).ToArray());
    }
}
