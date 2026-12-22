using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Knowledge;

public sealed class DatabaseRelationship : BaseEntity
{
    public int RelationshipId { get; set; }

    public string RelationshipName { get; set; } = string.Empty;

    public int FromTableId { get; set; }

    public DatabaseTable FromTable { get; set; } = null!;

    public int ToTableId { get; set; }

    public DatabaseTable ToTable { get; set; } = null!;

    public string RelationshipType { get; set; } = "ManyToOne";

    public string DefaultJoinType { get; set; } = "INNER";

    public string SourceType { get; set; } = "Manual";

    public string? Description { get; set; }

    public string ApprovalStatus { get; set; } = "Pending";

    public DateTime? LastValidatedAt { get; set; }

    public string? ValidationStatus { get; set; }

    public List<RelationshipColumn> Columns { get; set; } = [];
}
