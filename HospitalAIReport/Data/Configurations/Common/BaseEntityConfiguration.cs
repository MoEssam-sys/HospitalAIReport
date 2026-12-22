using HospitalAIReport.Data.Entities.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Common;

public static class BaseEntityConfiguration
{
    public static void Configure<TEntity>(
        EntityTypeBuilder<TEntity> builder)
        where TEntity : BaseEntity
    {
        builder.Property(entity => entity.IsActive)
            .HasDefaultValue(true);

        builder.Property(entity => entity.CreatedAt)
            .HasColumnType("datetime2")
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.Property(entity => entity.UpdatedAt)
            .HasColumnType("datetime2");

        builder.Property(entity => entity.CreatedBy)
            .HasMaxLength(100);

        builder.Property(entity => entity.UpdatedBy)
            .HasMaxLength(100);

        builder.Property(entity => entity.RowVersion)
            .IsRowVersion();
    }
}
