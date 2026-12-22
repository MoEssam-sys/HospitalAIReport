using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Core;

public sealed class ReportExecutionLogConfiguration : IEntityTypeConfiguration<ReportExecutionLog>
{
    public void Configure(EntityTypeBuilder<ReportExecutionLog> builder)
    {
        builder.ToTable("ReportExecutionLogs", "Core");
        builder.HasKey(log => log.ReportExecutionLogId);
        builder.Property(log => log.ReportExecutionLogId).UseIdentityColumn();

        builder.HasIndex(log => log.RequestId).IsUnique();
        builder.HasIndex(log => log.RequestedAt);
        builder.HasIndex(log => new { log.ExecutionStatus, log.RequestedAt });

        builder.Property(log => log.RequestedAt).HasColumnType("datetime2");
        builder.Property(log => log.CompletedAt).HasColumnType("datetime2");
        builder.Property(log => log.UserQuestion).HasMaxLength(2000);
        builder.Property(log => log.ReportTitle).HasMaxLength(500);
        builder.Property(log => log.AIResponseStatus)
            .IsUnicode(false)
            .HasMaxLength(30);
        builder.Property(log => log.AIModel).HasMaxLength(150);

        builder.Property(log => log.GeneratedSql).HasColumnType("nvarchar(max)");
        builder.Property(log => log.ExecutedSql).HasColumnType("nvarchar(max)");
        builder.Property(log => log.ParameterMetadata).HasColumnType("nvarchar(max)");
        builder.Property(log => log.ValidationStatus)
            .IsUnicode(false)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(log => log.ExecutionStatus)
            .IsUnicode(false)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(log => log.FailureStage)
            .IsUnicode(false)
            .HasMaxLength(50);

        builder.HasOne(log => log.DataSource)
            .WithMany()
            .HasForeignKey(log => log.DataSourceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(log => log.ErrorEvent)
            .WithMany()
            .HasForeignKey(log => log.ErrorEventId)
            .OnDelete(DeleteBehavior.SetNull);

        BaseEntityConfiguration.Configure(builder);
    }
}
