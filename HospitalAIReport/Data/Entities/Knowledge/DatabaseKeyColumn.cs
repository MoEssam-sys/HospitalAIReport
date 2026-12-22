using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Knowledge;

public sealed class DatabaseKeyColumn : BaseEntity
{
    public int KeyColumnId { get; set; }

    public int KeyId { get; set; }

    public DatabaseKey Key { get; set; } = null!;

    public int ColumnId { get; set; }

    public DatabaseColumn Column { get; set; } = null!;

    public int OrdinalPosition { get; set; }
}
