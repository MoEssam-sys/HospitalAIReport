using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Knowledge;

public sealed class DatabaseColumnConfiguration
    : IEntityTypeConfiguration<DatabaseColumn>
{
    public void Configure(EntityTypeBuilder<DatabaseColumn> builder)
    {
        builder.ToTable("Columns", "Knowledge");
        builder.HasKey(column => column.ColumnId);
        builder.HasIndex(column => new { column.TableId, column.ColumnName })
            .IsUnique();
        builder.Property(column => column.ColumnName).HasMaxLength(128).IsRequired();
        builder.Property(column => column.DataType).HasMaxLength(128).IsRequired();
        builder.Property(column => column.DisplayNameAr).HasMaxLength(200);
        builder.Property(column => column.DisplayNameEn).HasMaxLength(200);
        builder.Property(column => column.UsageType).HasMaxLength(30);
        builder.Property(column => column.ApprovalStatus).HasMaxLength(20).IsRequired();
        builder.Property(column => column.LastSeenAt).HasColumnType("datetime2");
        BaseEntityConfiguration.Configure(builder);
    }
}
