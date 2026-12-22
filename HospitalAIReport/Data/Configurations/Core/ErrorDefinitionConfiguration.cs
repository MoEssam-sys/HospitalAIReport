using HospitalAIReport.Data.Configurations.Common;
using HospitalAIReport.Data.Entities.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalAIReport.Data.Configurations.Core;

public sealed class ErrorDefinitionConfiguration : IEntityTypeConfiguration<ErrorDefinition>
{
    public void Configure(EntityTypeBuilder<ErrorDefinition> builder)
    {
        builder.ToTable("ErrorDefinitions", "Core");
        builder.HasKey(item => item.ErrorCode);

        builder.Property(item => item.ErrorCode)
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(item => item.UserMessage)
            .HasMaxLength(500)
            .IsRequired();
        builder.Property(item => item.AdminGuidance)
            .HasMaxLength(1500)
            .IsRequired();
        builder.Property(item => item.Category)
            .HasMaxLength(50)
            .IsRequired();

        builder.HasMany(item => item.Events)
            .WithOne(item => item.Definition)
            .HasForeignKey(item => item.ErrorCode)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(
            new ErrorDefinition
            {
                ErrorCode = "REPORT_RELATION_NOT_CONFIGURED",
                Category = "ReportConfiguration",
                UserMessage = "عذرًا، لم نتمكن من تجهيز التقرير المطلوب حاليًا. يُرجى التواصل مع فريق تقنية المعلومات للمساعدة.",
                AdminGuidance = "راجع العلاقات المعتمدة بين الجداول، ثم طابق تفاصيل الأعمدة المسجلة في سجل الأخطاء.",
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                RowVersion = []
            },
            new ErrorDefinition
            {
                ErrorCode = "REPORT_TABLE_NOT_AVAILABLE",
                Category = "ReportConfiguration",
                UserMessage = "عذرًا، لم نتمكن من تجهيز التقرير المطلوب حاليًا. يُرجى التواصل مع فريق تقنية المعلومات للمساعدة.",
                AdminGuidance = "راجع اعتماد الجداول في مخطط قاعدة البيانات وصلاحيات التقارير.",
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                RowVersion = []
            },
            new ErrorDefinition
            {
                ErrorCode = "REPORT_UNEXPECTED_ERROR",
                Category = "General",
                UserMessage = "عذرًا، لم نتمكن من تجهيز التقرير المطلوب حاليًا. يُرجى التواصل مع فريق تقنية المعلومات للمساعدة.",
                AdminGuidance = "راجع التفاصيل الفنية المسجلة لهذا الخطأ وحدد الإعداد أو الخدمة التي تحتاج إلى معالجة.",
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                RowVersion = []
            });

        BaseEntityConfiguration.Configure(builder);
    }
}
