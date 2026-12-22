using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Knowledge;

public sealed class RelationshipColumnConfiguration
    : IEntityTypeConfiguration<RelationshipColumn>
{
    public void Configure(EntityTypeBuilder<RelationshipColumn> builder)
    {
        builder.ToTable("RelationshipColumns", "Knowledge");
        builder.HasKey(column => column.RelationshipColumnId);
        builder.HasIndex(column => new
        {
            column.RelationshipId,
            column.OrdinalPosition
        }).IsUnique();
        builder.HasIndex(column => new
        {
            column.RelationshipId,
            column.FromColumnId,
            column.ToColumnId
        }).IsUnique();

        builder.HasOne(column => column.FromColumn)
            .WithMany()
            .HasForeignKey(column => column.FromColumnId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(column => column.ToColumn)
            .WithMany()
            .HasForeignKey(column => column.ToColumnId)
            .OnDelete(DeleteBehavior.Restrict);

        BaseEntityConfiguration.Configure(builder);
    }
}
