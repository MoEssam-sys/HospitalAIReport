using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalAIReport.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReportExecutionLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReportExecutionLogs",
                schema: "Core",
                columns: table => new
                {
                    ReportExecutionLogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataSourceId = table.Column<int>(type: "int", nullable: true),
                    UserQuestion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReportTitle = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AIResponseStatus = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    AIModel = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AIAttemptCount = table.Column<int>(type: "int", nullable: false),
                    GeneratedSql = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExecutedSql = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ValidationStatus = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    ParameterMetadata = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExecutionStatus = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    AIDurationMs = table.Column<long>(type: "bigint", nullable: true),
                    SqlDurationMs = table.Column<long>(type: "bigint", nullable: true),
                    TotalDurationMs = table.Column<long>(type: "bigint", nullable: true),
                    RowCount = table.Column<int>(type: "int", nullable: true),
                    IsTruncated = table.Column<bool>(type: "bit", nullable: false),
                    ErrorEventId = table.Column<long>(type: "bigint", nullable: true),
                    FailureStage = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportExecutionLogs", x => x.ReportExecutionLogId);
                    table.ForeignKey(
                        name: "FK_ReportExecutionLogs_DataSources_DataSourceId",
                        column: x => x.DataSourceId,
                        principalSchema: "Core",
                        principalTable: "DataSources",
                        principalColumn: "DataSourceId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportExecutionLogs_ErrorEvents_ErrorEventId",
                        column: x => x.ErrorEventId,
                        principalSchema: "Core",
                        principalTable: "ErrorEvents",
                        principalColumn: "ErrorEventId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReportExecutionLogs_DataSourceId",
                schema: "Core",
                table: "ReportExecutionLogs",
                column: "DataSourceId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportExecutionLogs_ErrorEventId",
                schema: "Core",
                table: "ReportExecutionLogs",
                column: "ErrorEventId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportExecutionLogs_ExecutionStatus_RequestedAt",
                schema: "Core",
                table: "ReportExecutionLogs",
                columns: new[] { "ExecutionStatus", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ReportExecutionLogs_RequestedAt",
                schema: "Core",
                table: "ReportExecutionLogs",
                column: "RequestedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ReportExecutionLogs_RequestId",
                schema: "Core",
                table: "ReportExecutionLogs",
                column: "RequestId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReportExecutionLogs",
                schema: "Core");
        }
    }
}
