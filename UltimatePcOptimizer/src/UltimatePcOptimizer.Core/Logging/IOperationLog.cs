namespace UltimatePcOptimizer.Core.Logging;

public enum LogLevel { Info, Warning, Error }

/// <summary>
/// Operation journal (spec fiche 14). Records time, operation, result, error code
/// and a transaction id. MUST NEVER record passwords, tokens, keys or personal
/// content. Implementations rotate and protect the log.
/// </summary>
public interface IOperationLog
{
    /// <param name="transactionId">Correlates all steps of one operation (fiche 13/14).</param>
    void Write(LogLevel level, string operation, string result, string transactionId, string? errorCode = null);
}

/// <summary>A no-op log for tests and headless use.</summary>
public sealed class NullOperationLog : IOperationLog
{
    public static readonly NullOperationLog Instance = new();
    public void Write(LogLevel level, string operation, string result, string transactionId, string? errorCode = null) { }
}
