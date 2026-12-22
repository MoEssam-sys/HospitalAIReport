using HospitalAIReport.Data.Entities.Core;
using HospitalAIReport.Data.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Core;

public sealed class DataSourceConfiguration
    : IEntityTypeConfiguration<DataSource>
{
    public void Configure(EntityTypeBuilder<DataSource> builder)
    {
        builder.ToTable("DataSources", "Core");
        builder.HasKey(source => source.DataSourceId);

        builder.Property(source => source.Code)
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(source => source.Code)
            .IsUnique();

        builder.Property(source => source.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(source => source.ProviderType)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(source => source.ServerName)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(source => source.DatabaseName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(source => source.AuthenticationType)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(source => source.CredentialReference)
            .HasMaxLength(250);

        builder.HasIndex(source => source.IsDefault)
            .IsUnique()
            .HasFilter("[IsDefault] = 1");

        builder.Property(source => source.LastSyncAt)
            .HasColumnType("datetime2");

        builder.Property(source => source.LastConnectionTestAt)
            .HasColumnType("datetime2");

        builder.Property(source => source.Description)
            .HasMaxLength(500);

        BaseEntityConfiguration.Configure(builder);
    }
}
