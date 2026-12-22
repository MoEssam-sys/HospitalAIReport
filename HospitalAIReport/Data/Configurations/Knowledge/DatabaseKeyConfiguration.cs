using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Knowledge;

public sealed class DatabaseKeyConfiguration : IEntityTypeConfiguration<DatabaseKey>
{
    public void Configure(EntityTypeBuilder<DatabaseKey> builder)
    {
        builder.ToTable("Keys", "Knowledge");
        builder.HasKey(key => key.KeyId);
        builder.HasIndex(key => new { key.TableId, key.KeyName }).IsUnique();

        builder.Property(key => key.KeyName).HasMaxLength(200).IsRequired();
        builder.Property(key => key.KeyType).HasMaxLength(30).IsRequired();
        builder.Property(key => key.LastSeenAt).HasColumnType("datetime2");

        builder.HasOne(key => key.Table)
            .WithMany(table => table.Keys)
            .HasForeignKey(key => key.TableId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(key => key.Columns)
            .WithOne(column => column.Key)
            .HasForeignKey(column => column.KeyId)
            .OnDelete(DeleteBehavior.Restrict);

        BaseEntityConfiguration.Configure(builder);
    }
}
