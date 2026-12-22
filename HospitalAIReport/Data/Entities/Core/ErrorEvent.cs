using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Core;

public sealed class ErrorEvent : BaseEntity
{
    public long ErrorEventId { get; set; }

    public string ErrorCode { get; set; } = string.Empty;

    public string Status { get; set; } = "New";

    public DateTime OccurredAt { get; set; }

    public string TechnicalMessage { get; set; } = string.Empty;

    public string? TechnicalDetails { get; set; }

    public string? Source { get; set; }

    public string? ResolutionNote { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public ErrorDefinition? Definition { get; set; }
}
