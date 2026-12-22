using UltimatePcOptimizer.Core.Abstractions;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Error classes required by spec fiche 14.</summary>
public enum ErrorCategory { None, Permission, Compatibility, Dependency, Refused, Timeout, System }

/// <summary>
/// Maps change outcomes and exceptions to the spec's error categories (fiche 14:
/// permission / compatibilité / dépendance / opération refusée / délai dépassé /
/// erreur système) with a short French user-facing label. Pure and unit-tested; used
/// to give every failure an explainable, diagnosable class (fiche 106).
/// </summary>
public static class ErrorClassifier
{
    public static ErrorCategory FromOutcome(ChangeOutcome outcome) => outcome switch
    {
        ChangeOutcome.Applied or ChangeOutcome.AlreadyAtDesiredValue => ErrorCategory.None,
        ChangeOutcome.PermissionDenied => ErrorCategory.Permission,
        ChangeOutcome.NotSupported => ErrorCategory.Compatibility,
        ChangeOutcome.SkippedPreconditionFailed => ErrorCategory.Dependency,
        ChangeOutcome.Failed => ErrorCategory.System,
        _ => ErrorCategory.System
    };

    public static ErrorCategory FromException(Exception ex) => ex switch
    {
        UnauthorizedAccessException => ErrorCategory.Permission,
        TimeoutException => ErrorCategory.Timeout,
        NotSupportedException or PlatformNotSupportedException => ErrorCategory.Compatibility,
        OperationCanceledException => ErrorCategory.Refused,
        _ => ErrorCategory.System
    };

    public static string Label(ErrorCategory category) => category switch
    {
        ErrorCategory.None => "OK",
        ErrorCategory.Permission => "Permission insuffisante",
        ErrorCategory.Compatibility => "Non compatible",
        ErrorCategory.Dependency => "Prérequis manquant",
        ErrorCategory.Refused => "Opération refusée",
        ErrorCategory.Timeout => "Délai dépassé",
        _ => "Erreur système"
    };
}
