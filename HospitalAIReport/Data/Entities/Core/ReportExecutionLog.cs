using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Core;

public sealed class ReportExecutionLog : BaseEntity
{
    public long ReportExecutionLogId { get; set; }

    public Guid RequestId { get; set; } = Guid.NewGuid();

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    public int? DataSourceId { get; set; }

    // Store only sanitized text. Leave it null if redaction cannot be guaranteed.
    public string? UserQuestion { get; set; }

    public string? ReportTitle { get; set; }

    public string? AIResponseStatus { get; set; }

    public string? AIModel { get; set; }

    public int AIAttemptCount { get; set; }

    public string? GeneratedSql { get; set; }

    public string? ExecutedSql { get; set; }

    public string ValidationStatus { get; set; } = "NotRun";

    // Parameter names and SQL types only, never values.
    public string? ParameterMetadata { get; set; }

    public string ExecutionStatus { get; set; } = "NotRun";

    public long? AIDurationMs { get; set; }

    public long? SqlDurationMs { get; set; }

    public long? TotalDurationMs { get; set; }

    public int? RowCount { get; set; }

    public bool IsTruncated { get; set; }

    public long? ErrorEventId { get; set; }

    public string? FailureStage { get; set; }

    public DataSource? DataSource { get; set; }

    public ErrorEvent? ErrorEvent { get; set; }
}
