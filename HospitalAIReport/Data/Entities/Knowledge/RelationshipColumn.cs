using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Knowledge;

public sealed class RelationshipColumn : BaseEntity
{
    public int RelationshipColumnId { get; set; }

    public int RelationshipId { get; set; }

    public DatabaseRelationship Relationship { get; set; } = null!;

    public int FromColumnId { get; set; }

    public DatabaseColumn FromColumn { get; set; } = null!;

    public int ToColumnId { get; set; }

    public DatabaseColumn ToColumn { get; set; } = null!;

    public int OrdinalPosition { get; set; }
}
