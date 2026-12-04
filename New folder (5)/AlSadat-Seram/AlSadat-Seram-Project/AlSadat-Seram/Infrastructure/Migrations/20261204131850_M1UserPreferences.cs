using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M1UserPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserPreferences",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Language = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false, defaultValue: "ar"),
                    Theme = table.Column<byte>(type: "tinyint", nullable: false),
                    Digits = table.Column<byte>(type: "tinyint", nullable: false),
                    DefaultPaper = table.Column<byte>(type: "tinyint", nullable: false),
                    LastPaperByDocument = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DashboardLayout = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserPreferences", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserPreferences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            // Users who picked English keep it (contract M1 §1.5); Arabic is the default, so it needs no row.
            migrationBuilder.Sql("""
                INSERT INTO UserPreferences (UserId, Language, Theme, Digits, DefaultPaper, UpdatedAt)
                SELECT Id, 'en', 1, 1, 1, SYSUTCDATETIME()
                FROM AspNetUsers
                WHERE PreferredLanguage = 'en'
                """);

            migrationBuilder.DropColumn(
                name: "PreferredLanguage",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PreferredLanguage",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "ar");

            migrationBuilder.Sql("""
                UPDATE u SET PreferredLanguage = p.Language
                FROM AspNetUsers u
                JOIN UserPreferences p ON p.UserId = u.Id
                """);

            migrationBuilder.DropTable(
                name: "UserPreferences");
        }
    }
}
