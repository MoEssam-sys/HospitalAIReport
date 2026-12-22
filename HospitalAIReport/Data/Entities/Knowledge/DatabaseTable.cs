using HospitalAIReport.Data.Entities.Common;
using HospitalAIReport.Data.Entities.Core;

namespace HospitalAIReport.Data.Entities.Knowledge;

public sealed class DatabaseTable : BaseEntity
{
    public int TableId { get; set; }

    public int DataSourceId { get; set; }

    public DataSource DataSource { get; set; } = null!;

    public int? DomainId { get; set; }

    public Domain? Domain { get; set; }

    public string SchemaName { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public string ObjectType { get; set; } = "Table";

    public string? DisplayNameAr { get; set; }

    public string? DisplayNameEn { get; set; }

    public string? Description { get; set; }

    public string? RowMeaning { get; set; }

    public bool IsAllowedForAI { get; set; }

    public bool IsPresent { get; set; } = true;

    public string ApprovalStatus { get; set; } = "Pending";

    public DateTime? LastSeenAt { get; set; }

    public List<DatabaseColumn> Columns { get; set; } = [];

    public List<DatabaseKey> Keys { get; set; } = [];
}
