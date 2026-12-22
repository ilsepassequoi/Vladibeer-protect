using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Reporting;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SecurityPostureTests
{
    [Fact]
    public void Guarantees_are_present_and_complete()
    {
        Assert.NotEmpty(SecurityPosture.Guarantees);
        Assert.All(SecurityPosture.Guarantees, g =>
        {
            Assert.False(string.IsNullOrWhiteSpace(g.Title));
            Assert.False(string.IsNullOrWhiteSpace(g.Detail));
        });
        // Key invariants are stated (ASCII-safe substrings to avoid accent normalization issues).
        Assert.Contains(SecurityPosture.Guarantees, g => g.Title.Contains("Lecture seule"));
        Assert.Contains(SecurityPosture.Guarantees, g => g.Title.Contains("locales"));
    }

    [Fact]
    public void Report_includes_security_footer()
    {
        var report = new AuditReport(System.Guid.NewGuid(), System.DateTimeOffset.UtcNow,
            Build.Inventory(), System.Array.Empty<AuditFinding>(), System.Array.Empty<Recommendation>());
        var html = HtmlReportWriter.Render(report);
        Assert.Contains("Garanties", html);
        Assert.Contains("Journaux", html); // from the "data stays local" guarantee detail
    }
}
