using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Core;

public sealed class SystemSetting : BaseEntity
{
    public int SettingId { get; set; }

    public string SettingKey { get; set; } = string.Empty;

    public string SettingValue { get; set; } = string.Empty;

    public string ValueType { get; set; } = "String";

    public string Category { get; set; } = "General";

    public string? Description { get; set; }

    public bool IsEditable { get; set; }
}
