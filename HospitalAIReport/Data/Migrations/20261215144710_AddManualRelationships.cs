using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalAIReport.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddManualRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Relationships",
                schema: "Knowledge",
                columns: table => new
                {
                    RelationshipId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RelationshipName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FromTableId = table.Column<int>(type: "int", nullable: false),
                    ToTableId = table.Column<int>(type: "int", nullable: false),
                    RelationshipType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DefaultJoinType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ApprovalStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LastValidatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ValidationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Relationships", x => x.RelationshipId);
                    table.ForeignKey(
                        name: "FK_Relationships_Tables_FromTableId",
                        column: x => x.FromTableId,
                        principalSchema: "Knowledge",
                        principalTable: "Tables",
                        principalColumn: "TableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Relationships_Tables_ToTableId",
                        column: x => x.ToTableId,
                        principalSchema: "Knowledge",
                        principalTable: "Tables",
                        principalColumn: "TableId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RelationshipColumns",
                schema: "Knowledge",
                columns: table => new
                {
                    RelationshipColumnId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RelationshipId = table.Column<int>(type: "int", nullable: false),
                    FromColumnId = table.Column<int>(type: "int", nullable: false),
                    ToColumnId = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_RelationshipColumns", x => x.RelationshipColumnId);
                    table.ForeignKey(
                        name: "FK_RelationshipColumns_Columns_FromColumnId",
                        column: x => x.FromColumnId,
                        principalSchema: "Knowledge",
                        principalTable: "Columns",
                        principalColumn: "ColumnId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RelationshipColumns_Columns_ToColumnId",
                        column: x => x.ToColumnId,
                        principalSchema: "Knowledge",
                        principalTable: "Columns",
                        principalColumn: "ColumnId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RelationshipColumns_Relationships_RelationshipId",
                        column: x => x.RelationshipId,
                        principalSchema: "Knowledge",
                        principalTable: "Relationships",
                        principalColumn: "RelationshipId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RelationshipColumns_FromColumnId",
                schema: "Knowledge",
                table: "RelationshipColumns",
                column: "FromColumnId");

            migrationBuilder.CreateIndex(
                name: "IX_RelationshipColumns_RelationshipId_FromColumnId_ToColumnId",
                schema: "Knowledge",
                table: "RelationshipColumns",
                columns: new[] { "RelationshipId", "FromColumnId", "ToColumnId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RelationshipColumns_RelationshipId_OrdinalPosition",
                schema: "Knowledge",
                table: "RelationshipColumns",
                columns: new[] { "RelationshipId", "OrdinalPosition" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RelationshipColumns_ToColumnId",
                schema: "Knowledge",
                table: "RelationshipColumns",
                column: "ToColumnId");

            migrationBuilder.CreateIndex(
                name: "IX_Relationships_FromTableId",
                schema: "Knowledge",
                table: "Relationships",
                column: "FromTableId");

            migrationBuilder.CreateIndex(
                name: "IX_Relationships_ToTableId",
                schema: "Knowledge",
                table: "Relationships",
                column: "ToTableId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RelationshipColumns",
                schema: "Knowledge");

            migrationBuilder.DropTable(
                name: "Relationships",
                schema: "Knowledge");
        }
    }
}
