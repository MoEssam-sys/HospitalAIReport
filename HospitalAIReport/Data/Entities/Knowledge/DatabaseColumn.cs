using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Knowledge;

public sealed class DatabaseColumn : BaseEntity
{
    public int ColumnId { get; set; }

    public int TableId { get; set; }

    public DatabaseTable Table { get; set; } = null!;

    public string ColumnName { get; set; } = string.Empty;

    public string DataType { get; set; } = string.Empty;

    public int? MaxLength { get; set; }

    public byte? Precision { get; set; }

    public byte? Scale { get; set; }

    public bool IsNullable { get; set; }

    public bool IsIdentity { get; set; }

    public bool IsComputed { get; set; }

    public int OrdinalPosition { get; set; }

    public string? DisplayNameAr { get; set; }

    public string? DisplayNameEn { get; set; }

    public string? Description { get; set; }

    public string? UsageType { get; set; }

    public bool AllowSelect { get; set; }

    public bool AllowFilter { get; set; }

    public bool AllowAggregate { get; set; }

    public bool AllowJoin { get; set; }

    public bool IsPresent { get; set; } = true;

    public string ApprovalStatus { get; set; } = "Pending";

    public DateTime? LastSeenAt { get; set; }
}
