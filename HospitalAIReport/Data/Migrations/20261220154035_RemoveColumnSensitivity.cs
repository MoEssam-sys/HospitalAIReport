using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalAIReport.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveColumnSensitivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSensitive",
                schema: "Knowledge",
                table: "Columns");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSensitive",
                schema: "Knowledge",
                table: "Columns",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
