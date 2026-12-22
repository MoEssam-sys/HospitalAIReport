using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Knowledge;

public sealed class DatabaseKey : BaseEntity
{
    public int KeyId { get; set; }

    public int TableId { get; set; }

    public DatabaseTable Table { get; set; } = null!;

    public string KeyName { get; set; } = string.Empty;

    public string KeyType { get; set; } = string.Empty;

    public bool IsPresent { get; set; } = true;

    public DateTime? LastSeenAt { get; set; }

    public List<DatabaseKeyColumn> Columns { get; set; } = [];
}
