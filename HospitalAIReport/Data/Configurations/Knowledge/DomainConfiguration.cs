using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Knowledge;

public sealed class DomainConfiguration : IEntityTypeConfiguration<Domain>
{
    public void Configure(EntityTypeBuilder<Domain> builder)
    {
        builder.ToTable("Domains", "Knowledge");
        builder.HasKey(domain => domain.DomainId);
        builder.HasIndex(domain => domain.Code).IsUnique();
        builder.Property(domain => domain.Code).HasMaxLength(50).IsRequired();
        builder.Property(domain => domain.NameAr).HasMaxLength(150).IsRequired();
        builder.Property(domain => domain.NameEn).HasMaxLength(150).IsRequired();
        builder.Property(domain => domain.Description).HasMaxLength(1000);
        builder.HasOne(domain => domain.ParentDomain)
            .WithMany()
            .HasForeignKey(domain => domain.ParentDomainId)
            .OnDelete(DeleteBehavior.Restrict);
        BaseEntityConfiguration.Configure(builder);
    }
}
