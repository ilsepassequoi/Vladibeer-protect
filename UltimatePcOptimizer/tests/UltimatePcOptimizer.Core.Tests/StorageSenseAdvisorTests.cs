using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StorageSenseAdvisorTests
{
    private static StorageSenseConfig Cfg(
        bool enabled = true,
        StorageSenseCadence cadence = StorageSenseCadence.WhenLowOnDisk,
        bool temp = true,
        int bin = 30,
        int downloads = 0)
        => new(enabled, cadence, temp, bin, downloads);

    [Fact]
    public void Disabled_is_optional_and_safe()
    {
        var a = StorageSenseAdvisor.Advise(Cfg(enabled: false));
        Assert.Equal(StorageSenseVerdict.Disabled, a.Verdict);
        Assert.False(a.DownloadsAutoDeleteActive);
        Assert.Contains("désactivé", a.Advice);
        Assert.Contains("Jamais", a.Advice);
    }

    [Fact]
    public void Disabled_ignores_other_fields_no_downloads_risk()
    {
        // Même avec une rétention Téléchargements non nulle : s'il est désactivé, rien n'est supprimé.
        var a = StorageSenseAdvisor.Advise(Cfg(enabled: false, downloads: 30));
        Assert.Equal(StorageSenseVerdict.Disabled, a.Verdict);
        Assert.False(a.DownloadsAutoDeleteActive);
    }

    [Fact]
    public void Enabled_with_downloads_never_is_healthy()
    {
        var a = StorageSenseAdvisor.Advise(Cfg(downloads: 0, temp: true, bin: 30));
        Assert.Equal(StorageSenseVerdict.HealthyConfiguration, a.Verdict);
        Assert.False(a.DownloadsAutoDeleteActive);
        Assert.Contains("Configuration sûre", a.Advice);
        Assert.DoesNotContain("fichiers temporaires est désactivé", a.Advice);
    }

    [Fact]
    public void Enabled_with_downloads_retention_is_a_data_loss_risk()
    {
        var a = StorageSenseAdvisor.Advise(Cfg(downloads: 30));
        Assert.Equal(StorageSenseVerdict.DownloadsAtRisk, a.Verdict);
        Assert.True(a.DownloadsAutoDeleteActive);
        Assert.Contains("30 jours", a.Advice);
        Assert.Contains("Jamais", a.Advice);
        Assert.Contains("sécurité des données", a.Advice);
    }

    [Fact]
    public void Negative_downloads_retention_counts_as_never()
    {
        var a = StorageSenseAdvisor.Advise(Cfg(downloads: -1));
        Assert.Equal(StorageSenseVerdict.HealthyConfiguration, a.Verdict);
        Assert.False(a.DownloadsAutoDeleteActive);
    }

    [Fact]
    public void Temp_cleanup_off_adds_a_safe_suggestion_note()
    {
        var a = StorageSenseAdvisor.Advise(Cfg(temp: false, downloads: 0));
        Assert.Equal(StorageSenseVerdict.HealthyConfiguration, a.Verdict);
        Assert.Contains("fichiers temporaires est désactivé", a.Advice);
    }

    [Fact]
    public void Enabled_but_cadence_off_is_flagged()
    {
        var a = StorageSenseAdvisor.Advise(Cfg(cadence: StorageSenseCadence.Off, downloads: 0));
        Assert.Contains("cadence est sur « Off »", a.Advice);
    }

    [Fact]
    public void Downloads_risk_takes_precedence_but_still_carries_notes()
    {
        var a = StorageSenseAdvisor.Advise(Cfg(cadence: StorageSenseCadence.Off, temp: false, downloads: 14));
        Assert.Equal(StorageSenseVerdict.DownloadsAtRisk, a.Verdict);
        Assert.Contains("14 jours", a.Advice);
        Assert.Contains("fichiers temporaires est désactivé", a.Advice);
        Assert.Contains("cadence est sur « Off »", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_states()
    {
        var cadences = new[]
        {
            StorageSenseCadence.Off, StorageSenseCadence.WhenLowOnDisk,
            StorageSenseCadence.Daily, StorageSenseCadence.Weekly, StorageSenseCadence.Monthly
        };
        foreach (var enabled in new[] { true, false })
            foreach (var cadence in cadences)
                foreach (var temp in new[] { true, false })
                    foreach (var bin in new[] { 0, 14, 30, 60 })
                        foreach (var downloads in new[] { 0, 1, 14, 30, 60 })
                        {
                            var advice = StorageSenseAdvisor.Advise(
                                new StorageSenseConfig(enabled, cadence, temp, bin, downloads)).Advice;
                            Assert.False(string.IsNullOrWhiteSpace(advice));
                            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                        }
    }
}
