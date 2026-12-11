using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M2Departments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Department_DepartmentId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_DepartmentId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "AspNetUsers");

            migrationBuilder.RenameColumn(
                name: "UpdateBy",
                table: "Department",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdateAt",
                table: "Department",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                table: "Department",
                newName: "CreatedBy");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Department",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "Department",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "Department",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            // Contract M2 §1.6: a name becomes the Arabic one and a deleted department becomes inactive.
            migrationBuilder.Sql("""
                UPDATE [Department] SET [NameAr] = LEFT(LTRIM(RTRIM([Name])), 200), [IsActive] = IIF([IsDeleted] = 1, 0, 1);
                WITH copies AS (SELECT [Id], [NameAr], ROW_NUMBER() OVER (PARTITION BY [NameAr] ORDER BY [IsActive] DESC, [Id]) AS [Copy] FROM [Department])
                UPDATE copies SET [NameAr] = CONCAT(LEFT([NameAr], 180), N' (', [Id], N')') WHERE [Copy] > 1;
                """);

            migrationBuilder.DropColumn(
                name: "CreateAt",
                table: "Department");

            migrationBuilder.DropColumn(
                name: "DeleteBy",
                table: "Department");

            migrationBuilder.DropColumn(
                name: "DeleteAt",
                table: "Department");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Department");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Department");

            migrationBuilder.CreateIndex(
                name: "IX_Department_NameAr",
                table: "Department",
                column: "NameAr",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Department_NameAr",
                table: "Department");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Department");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "Department");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "Department");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "Department",
                newName: "UpdateBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Department",
                newName: "UpdateAt");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Department",
                newName: "CreateBy");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreateAt",
                table: "Department",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeleteBy",
                table: "Department",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeleteAt",
                table: "Department",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Department",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Department",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_DepartmentId",
                table: "AspNetUsers",
                column: "DepartmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Department_DepartmentId",
                table: "AspNetUsers",
                column: "DepartmentId",
                principalTable: "Department",
                principalColumn: "Id");
        }
    }
}
