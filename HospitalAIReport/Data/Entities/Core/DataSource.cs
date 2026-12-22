using HospitalAIReport.Data.Entities.Common;

namespace HospitalAIReport.Data.Entities.Core;

public sealed class DataSource : BaseEntity
{
    public int DataSourceId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string ProviderType { get; set; } = "SqlServer";

    public string ServerName { get; set; } = string.Empty;

    public string DatabaseName { get; set; } = string.Empty;

    public string AuthenticationType { get; set; } = "Windows";

    public string? CredentialReference { get; set; }

    public bool IsDefault { get; set; }

    public DateTime? LastSyncAt { get; set; }

    public DateTime? LastConnectionTestAt { get; set; }

    public string? Description { get; set; }
}
