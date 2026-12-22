using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Knowledge;

public sealed class DatabaseRelationshipConfiguration
    : IEntityTypeConfiguration<DatabaseRelationship>
{
    public void Configure(EntityTypeBuilder<DatabaseRelationship> builder)
    {
        builder.ToTable("Relationships", "Knowledge");
        builder.HasKey(relationship => relationship.RelationshipId);
        builder.Property(relationship => relationship.RelationshipName)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(relationship => relationship.RelationshipType)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(relationship => relationship.DefaultJoinType)
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(relationship => relationship.SourceType)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(relationship => relationship.Description)
            .HasMaxLength(1000);
        builder.Property(relationship => relationship.ApprovalStatus)
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(relationship => relationship.ValidationStatus)
            .HasMaxLength(30);
        builder.Property(relationship => relationship.LastValidatedAt)
            .HasColumnType("datetime2");

        builder.HasOne(relationship => relationship.FromTable)
            .WithMany()
            .HasForeignKey(relationship => relationship.FromTableId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(relationship => relationship.ToTable)
            .WithMany()
            .HasForeignKey(relationship => relationship.ToTableId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(relationship => relationship.Columns)
            .WithOne(column => column.Relationship)
            .HasForeignKey(column => column.RelationshipId)
            .OnDelete(DeleteBehavior.Restrict);

        BaseEntityConfiguration.Configure(builder);
    }
}
