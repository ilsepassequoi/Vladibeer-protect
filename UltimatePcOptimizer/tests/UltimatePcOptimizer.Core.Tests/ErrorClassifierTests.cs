using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ErrorClassifierTests
{
    [Theory]
    [InlineData(ChangeOutcome.Applied, ErrorCategory.None)]
    [InlineData(ChangeOutcome.AlreadyAtDesiredValue, ErrorCategory.None)]
    [InlineData(ChangeOutcome.PermissionDenied, ErrorCategory.Permission)]
    [InlineData(ChangeOutcome.NotSupported, ErrorCategory.Compatibility)]
    [InlineData(ChangeOutcome.SkippedPreconditionFailed, ErrorCategory.Dependency)]
    [InlineData(ChangeOutcome.Failed, ErrorCategory.System)]
    public void Maps_outcome_to_category(ChangeOutcome outcome, ErrorCategory expected)
        => Assert.Equal(expected, ErrorClassifier.FromOutcome(outcome));

    [Fact]
    public void Maps_exceptions()
    {
        Assert.Equal(ErrorCategory.Permission, ErrorClassifier.FromException(new UnauthorizedAccessException()));
        Assert.Equal(ErrorCategory.Timeout, ErrorClassifier.FromException(new TimeoutException()));
        Assert.Equal(ErrorCategory.Compatibility, ErrorClassifier.FromException(new PlatformNotSupportedException()));
        Assert.Equal(ErrorCategory.Refused, ErrorClassifier.FromException(new OperationCanceledException()));
        Assert.Equal(ErrorCategory.System, ErrorClassifier.FromException(new InvalidOperationException()));
    }

    [Fact]
    public void Every_category_has_a_label()
    {
        foreach (ErrorCategory c in Enum.GetValues(typeof(ErrorCategory)))
            Assert.False(string.IsNullOrWhiteSpace(ErrorClassifier.Label(c)));
    }
}
