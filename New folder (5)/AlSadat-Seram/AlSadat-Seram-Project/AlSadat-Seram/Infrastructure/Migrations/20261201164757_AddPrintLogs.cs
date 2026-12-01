using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPrintLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PrintLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Template = table.Column<byte>(type: "tinyint", nullable: false),
                    DocumentType = table.Column<byte>(type: "tinyint", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    PaperSize = table.Column<byte>(type: "tinyint", nullable: false),
                    PrintedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PrintedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PrintedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrintLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrintLogs_AspNetUsers_PrintedBy",
                        column: x => x.PrintedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrintLogs_DocumentType_DocumentId_PrintedAt",
                table: "PrintLogs",
                columns: new[] { "DocumentType", "DocumentId", "PrintedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PrintLogs_PrintedBy_Template_PrintedAt",
                table: "PrintLogs",
                columns: new[] { "PrintedBy", "Template", "PrintedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrintLogs");
        }
    }
}
