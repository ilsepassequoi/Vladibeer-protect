using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WriteCachingAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Caching_off_suggests_enabling(bool flushingDisabled, bool backup)
    {
        var a = WriteCachingAdvisor.Advise(writeCachingEnabled: false,
            bufferFlushingDisabled: flushingDisabled, hasBatteryBackup: backup);
        Assert.Equal(WriteCachingVerdict.EnableWriteCaching, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Caching_on_flushing_on_is_safe_default(bool backup)
    {
        var a = WriteCachingAdvisor.Advise(writeCachingEnabled: true,
            bufferFlushingDisabled: false, hasBatteryBackup: backup);
        Assert.Equal(WriteCachingVerdict.CachingOnFlushingOnSafeDefault, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Flushing_disabled_without_backup_is_risky()
    {
        var a = WriteCachingAdvisor.Advise(writeCachingEnabled: true,
            bufferFlushingDisabled: true, hasBatteryBackup: false);
        Assert.Equal(WriteCachingVerdict.FlushingDisabledRiskyReenable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("corruption", a.Advice);
    }

    [Fact]
    public void Flushing_disabled_with_backup_is_acceptable()
    {
        var a = WriteCachingAdvisor.Advise(writeCachingEnabled: true,
            bufferFlushingDisabled: true, hasBatteryBackup: true);
        Assert.Equal(WriteCachingVerdict.FlushingDisabledWithBackupAcceptable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var caching in new[] { true, false })
            foreach (var flushingDisabled in new[] { true, false })
                foreach (var backup in new[] { true, false })
                {
                    var advice = WriteCachingAdvisor.Advise(caching, flushingDisabled, backup).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
