using HospitalAIReport.Data.Entities.Core;
using HospitalAIReport.Data.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Core;

public sealed class SystemSettingConfiguration
    : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.ToTable("Settings", "Core");
        builder.HasKey(setting => setting.SettingId);

        builder.Property(setting => setting.SettingKey)
            .HasMaxLength(150)
            .IsRequired();

        builder.HasIndex(setting => setting.SettingKey)
            .IsUnique();

        builder.Property(setting => setting.SettingValue)
            .IsRequired();

        builder.Property(setting => setting.ValueType)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(setting => setting.Category)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(setting => setting.Description)
            .HasMaxLength(500);

        builder.Property(setting => setting.IsEditable)
            .HasDefaultValue(false);

        BaseEntityConfiguration.Configure(builder);
    }
}
