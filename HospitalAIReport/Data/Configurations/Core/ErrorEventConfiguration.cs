using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Core;

public sealed class ErrorEventConfiguration : IEntityTypeConfiguration<ErrorEvent>
{
    public void Configure(EntityTypeBuilder<ErrorEvent> builder)
    {
        builder.ToTable("ErrorEvents", "Core");
        builder.HasKey(item => item.ErrorEventId);
        builder.Property(item => item.ErrorEventId).UseIdentityColumn();
        builder.Property(item => item.ErrorCode)
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(item => item.Status)
            .HasMaxLength(30)
            .HasDefaultValue("New")
            .IsRequired();
        builder.Property(item => item.OccurredAt)
            .HasColumnType("datetime2")
            .IsRequired();
        builder.Property(item => item.TechnicalMessage)
            .HasMaxLength(2000)
            .IsRequired();
        builder.Property(item => item.TechnicalDetails)
            .HasColumnType("nvarchar(max)");
        builder.Property(item => item.Source)
            .HasMaxLength(200);
        builder.Property(item => item.ResolutionNote)
            .HasMaxLength(1500);
        builder.Property(item => item.ResolvedAt)
            .HasColumnType("datetime2");

        builder.HasIndex(item => item.OccurredAt);
        builder.HasIndex(item => new { item.Status, item.OccurredAt });
        builder.HasIndex(item => new { item.ErrorCode, item.OccurredAt });

        BaseEntityConfiguration.Configure(builder);
    }
}
