using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Core;

public sealed class ErrorDefinition : BaseEntity
{
    public string ErrorCode { get; set; } = string.Empty;

    public string UserMessage { get; set; } = string.Empty;

    public string AdminGuidance { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public ICollection<ErrorEvent> Events { get; set; } = [];
}
