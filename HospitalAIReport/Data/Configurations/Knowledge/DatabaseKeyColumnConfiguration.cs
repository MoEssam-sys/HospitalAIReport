using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Knowledge;

public sealed class DatabaseKeyColumnConfiguration
    : IEntityTypeConfiguration<DatabaseKeyColumn>
{
    public void Configure(EntityTypeBuilder<DatabaseKeyColumn> builder)
    {
        builder.ToTable("KeyColumns", "Knowledge");
        builder.HasKey(column => column.KeyColumnId);
        builder.HasIndex(column => new { column.KeyId, column.OrdinalPosition })
            .IsUnique();
        builder.HasIndex(column => new { column.KeyId, column.ColumnId })
            .IsUnique();

        builder.HasOne(column => column.Column)
            .WithMany()
            .HasForeignKey(column => column.ColumnId)
            .OnDelete(DeleteBehavior.Restrict);

        BaseEntityConfiguration.Configure(builder);
    }
}
