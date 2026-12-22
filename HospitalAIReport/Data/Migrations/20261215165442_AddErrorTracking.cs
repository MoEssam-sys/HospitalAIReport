using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace HospitalAIReport.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddErrorTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ErrorDefinitions",
                schema: "Core",
                columns: table => new
                {
                    ErrorCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UserMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AdminGuidance = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ErrorDefinitions", x => x.ErrorCode);
                });

            migrationBuilder.CreateTable(
                name: "ErrorEvents",
                schema: "Core",
                columns: table => new
                {
                    ErrorEventId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ErrorCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TechnicalMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    TechnicalDetails = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ErrorEvents", x => x.ErrorEventId);
                    table.ForeignKey(
                        name: "FK_ErrorEvents_ErrorDefinitions_ErrorCode",
                        column: x => x.ErrorCode,
                        principalSchema: "Core",
                        principalTable: "ErrorDefinitions",
                        principalColumn: "ErrorCode",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "Core",
                table: "ErrorDefinitions",
                columns: new[] { "ErrorCode", "AdminGuidance", "Category", "CreatedAt", "CreatedBy", "IsActive", "UpdatedAt", "UpdatedBy", "UserMessage" },
                values: new object[,]
                {
                    { "REPORT_RELATION_NOT_CONFIGURED", "راجع العلاقات المعتمدة بين الجداول، ثم طابق تفاصيل الأعمدة المسجلة في سجل الأخطاء.", "ReportConfiguration", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "عذرًا، لم نتمكن من تجهيز التقرير المطلوب حاليًا. يُرجى التواصل مع فريق تقنية المعلومات للمساعدة." },
                    { "REPORT_TABLE_NOT_AVAILABLE", "راجع اعتماد الجداول في مخطط قاعدة البيانات وصلاحيات التقارير.", "ReportConfiguration", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "عذرًا، لم نتمكن من تجهيز التقرير المطلوب حاليًا. يُرجى التواصل مع فريق تقنية المعلومات للمساعدة." },
                    { "REPORT_UNEXPECTED_ERROR", "راجع التفاصيل الفنية المسجلة لهذا الخطأ وحدد الإعداد أو الخدمة التي تحتاج إلى معالجة.", "General", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "عذرًا، لم نتمكن من تجهيز التقرير المطلوب حاليًا. يُرجى التواصل مع فريق تقنية المعلومات للمساعدة." }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ErrorEvents_ErrorCode_OccurredAt",
                schema: "Core",
                table: "ErrorEvents",
                columns: new[] { "ErrorCode", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ErrorEvents_OccurredAt",
                schema: "Core",
                table: "ErrorEvents",
                column: "OccurredAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ErrorEvents",
                schema: "Core");

            migrationBuilder.DropTable(
                name: "ErrorDefinitions",
                schema: "Core");
        }
    }
}
