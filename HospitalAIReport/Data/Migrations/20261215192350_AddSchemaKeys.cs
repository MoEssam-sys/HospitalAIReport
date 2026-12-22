using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalAIReport.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSchemaKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Keys",
                schema: "Knowledge",
                columns: table => new
                {
                    KeyId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TableId = table.Column<int>(type: "int", nullable: false),
                    KeyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    KeyType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsPresent = table.Column<bool>(type: "bit", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Keys", x => x.KeyId);
                    table.ForeignKey(
                        name: "FK_Keys_Tables_TableId",
                        column: x => x.TableId,
                        principalSchema: "Knowledge",
                        principalTable: "Tables",
                        principalColumn: "TableId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KeyColumns",
                schema: "Knowledge",
                columns: table => new
                {
                    KeyColumnId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KeyId = table.Column<int>(type: "int", nullable: false),
                    ColumnId = table.Column<int>(type: "int", nullable: false),
                    OrdinalPosition = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KeyColumns", x => x.KeyColumnId);
                    table.ForeignKey(
                        name: "FK_KeyColumns_Columns_ColumnId",
                        column: x => x.ColumnId,
                        principalSchema: "Knowledge",
                        principalTable: "Columns",
                        principalColumn: "ColumnId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KeyColumns_Keys_KeyId",
                        column: x => x.KeyId,
                        principalSchema: "Knowledge",
                        principalTable: "Keys",
                        principalColumn: "KeyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KeyColumns_ColumnId",
                schema: "Knowledge",
                table: "KeyColumns",
                column: "ColumnId");

            migrationBuilder.CreateIndex(
                name: "IX_KeyColumns_KeyId_ColumnId",
                schema: "Knowledge",
                table: "KeyColumns",
                columns: new[] { "KeyId", "ColumnId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KeyColumns_KeyId_OrdinalPosition",
                schema: "Knowledge",
                table: "KeyColumns",
                columns: new[] { "KeyId", "OrdinalPosition" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Keys_TableId_KeyName",
                schema: "Knowledge",
                table: "Keys",
                columns: new[] { "TableId", "KeyName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KeyColumns",
                schema: "Knowledge");

            migrationBuilder.DropTable(
                name: "Keys",
                schema: "Knowledge");
        }
    }
}
