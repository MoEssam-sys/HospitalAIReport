using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Knowledge;

public sealed class DatabaseTableConfiguration
    : IEntityTypeConfiguration<DatabaseTable>
{
    public void Configure(EntityTypeBuilder<DatabaseTable> builder)
    {
        builder.ToTable("Tables", "Knowledge");
        builder.HasKey(table => table.TableId);
        builder.HasIndex(table => new
        {
            table.DataSourceId,
            table.SchemaName,
            table.TableName
        }).IsUnique();

        builder.Property(table => table.SchemaName).HasMaxLength(128).IsRequired();
        builder.Property(table => table.TableName).HasMaxLength(128).IsRequired();
        builder.Property(table => table.ObjectType).HasMaxLength(20).IsRequired();
        builder.Property(table => table.DisplayNameAr).HasMaxLength(200);
        builder.Property(table => table.DisplayNameEn).HasMaxLength(200);
        builder.Property(table => table.RowMeaning).HasMaxLength(500);
        builder.Property(table => table.ApprovalStatus).HasMaxLength(20).IsRequired();
        builder.Property(table => table.LastSeenAt).HasColumnType("datetime2");

        builder.HasOne(table => table.DataSource)
            .WithMany()
            .HasForeignKey(table => table.DataSourceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(table => table.Domain)
            .WithMany()
            .HasForeignKey(table => table.DomainId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(table => table.Columns)
            .WithOne(column => column.Table)
            .HasForeignKey(column => column.TableId)
            .OnDelete(DeleteBehavior.Restrict);
        BaseEntityConfiguration.Configure(builder);
    }
}
