using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalAIReport.Data.Migrations
{
    /// <inheritdoc />
    public partial class TrackErrorResolution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ResolutionNote",
                schema: "Core",
                table: "ErrorEvents",
                type: "nvarchar(1500)",
                maxLength: 1500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolvedAt",
                schema: "Core",
                table: "ErrorEvents",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                schema: "Core",
                table: "ErrorEvents",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "New");

            migrationBuilder.CreateIndex(
                name: "IX_ErrorEvents_Status_OccurredAt",
                schema: "Core",
                table: "ErrorEvents",
                columns: new[] { "Status", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ErrorEvents_Status_OccurredAt",
                schema: "Core",
                table: "ErrorEvents");

            migrationBuilder.DropColumn(
                name: "ResolutionNote",
                schema: "Core",
                table: "ErrorEvents");

            migrationBuilder.DropColumn(
                name: "ResolvedAt",
                schema: "Core",
                table: "ErrorEvents");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "Core",
                table: "ErrorEvents");
        }
    }
}
