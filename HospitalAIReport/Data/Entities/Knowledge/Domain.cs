using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Knowledge;

public sealed class Domain : BaseEntity
{
    public int DomainId { get; set; }

    public int? ParentDomainId { get; set; }

    public Domain? ParentDomain { get; set; }

    public string Code { get; set; } = string.Empty;

    public string NameAr { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int DisplayOrder { get; set; }
}
