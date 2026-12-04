using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M1PermissionMatrix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // M1-S2 (contract M1 §1.2–1.4, D64, D69, D71): the catalog becomes module → screen → permission,
            // and the permission categories arrive. The data steps keep every existing grant.
            migrationBuilder.DropForeignKey(
                name: "FK_Permissions_Modules_ModuleId",
                table: "Permissions");

            migrationBuilder.DropIndex(
                name: "IX_Permissions_ModuleId_Name",
                table: "Permissions");

            migrationBuilder.DropIndex(
                name: "IX_Modules_Name",
                table: "Modules");

            // Modules: Name → NameAr + NameEn (the seed writes the real names at startup).
            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "Modules",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "Modules",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.Sql("UPDATE [Modules] SET [NameAr] = LEFT([Name], 200);");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Modules");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Modules",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateTable(
                name: "PermissionCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PermissionScreens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModuleId = table.Column<int>(type: "int", nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionScreens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PermissionScreens_Modules_ModuleId",
                        column: x => x.ModuleId,
                        principalTable: "Modules",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CategoryPermissions",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    PermissionId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoryPermissions", x => new { x.CategoryId, x.PermissionId });
                    table.ForeignKey(
                        name: "FK_CategoryPermissions_PermissionCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "PermissionCategories",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CategoryPermissions_Permissions_PermissionId",
                        column: x => x.PermissionId,
                        principalTable: "Permissions",
                        principalColumn: "Id");
                });

            // D64: the two old HR codes go, with their grants (one-time exception before production).
            migrationBuilder.Sql("""
                DELETE FROM [UserPermissions] WHERE [PermissionId] IN
                    (SELECT [Id] FROM [Permissions] WHERE [Code] IN (N'HR.Employees.AssignPermissions', N'HR.Employees.RevokeSessions'));
                DELETE FROM [Permissions] WHERE [Code] IN (N'HR.Employees.AssignPermissions', N'HR.Employees.RevokeSessions');
                """);

            // One screen per existing code prefix ("HR.Employees.View" → "HR.Employees"); the seed
            // writes the real names and order at startup.
            migrationBuilder.Sql("""
                INSERT INTO [PermissionScreens] ([Code], [ModuleId], [NameAr], [NameEn], [SortOrder])
                SELECT DISTINCT LEFT([Code], LEN([Code]) - CHARINDEX('.', REVERSE([Code]))), [ModuleId],
                       LEFT([Code], LEN([Code]) - CHARINDEX('.', REVERSE([Code]))), NULL, 0
                FROM [Permissions];
                """);

            migrationBuilder.AddColumn<int>(
                name: "ScreenId",
                table: "Permissions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "Action",
                table: "Permissions",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSensitive",
                table: "Permissions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // PermissionAction: View 1, Create 2, Update 3, Delete 4, Confirm 5, Approve 6, Export 7, Print 8.
            migrationBuilder.Sql("""
                UPDATE p SET
                    [ScreenId] = s.[Id],
                    [Action] = CASE RIGHT(p.[Code], CHARINDEX('.', REVERSE(p.[Code])) - 1)
                        WHEN 'View' THEN 1 WHEN 'Create' THEN 2 WHEN 'Update' THEN 3 WHEN 'Delete' THEN 4
                        WHEN 'Confirm' THEN 5 WHEN 'Approve' THEN 6 WHEN 'Export' THEN 7 WHEN 'Print' THEN 8 END
                FROM [Permissions] p
                JOIN [PermissionScreens] s ON s.[Code] = LEFT(p.[Code], LEN(p.[Code]) - CHARINDEX('.', REVERSE(p.[Code])));
                """);

            migrationBuilder.AlterColumn<int>(
                name: "ScreenId",
                table: "Permissions",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "ModuleId",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Permissions");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Permissions",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_ScreenId_Action",
                table: "Permissions",
                columns: new[] { "ScreenId", "Action" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoryPermissions_PermissionId",
                table: "CategoryPermissions",
                column: "PermissionId");

            migrationBuilder.CreateIndex(
                name: "IX_PermissionCategories_NameAr",
                table: "PermissionCategories",
                column: "NameAr",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionScreens_Code",
                table: "PermissionScreens",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionScreens_ModuleId",
                table: "PermissionScreens",
                column: "ModuleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Permissions_PermissionScreens_ScreenId",
                table: "Permissions",
                column: "ScreenId",
                principalTable: "PermissionScreens",
                principalColumn: "Id");

            // The 7 categories made from the old roles (contract §1.7), with the fixed ids of
            // SeedPermissionCategory: HrEmployee 1, Accountant 2, Storekeeper 3, Employee 4,
            // Representative 5, Customer 6, Plumber 7. Users are put on them in M1UsersWithoutRoles.
            migrationBuilder.Sql("""
                SET IDENTITY_INSERT [PermissionCategories] ON;
                INSERT INTO [PermissionCategories] ([Id], [NameAr], [NameEn], [Description], [CreatedBy], [CreatedAt]) VALUES
                    (1, N'موظف HR', N'HR employee', NULL, NULL, SYSUTCDATETIME()),
                    (2, N'محاسب', N'Accountant', NULL, NULL, SYSUTCDATETIME()),
                    (3, N'أمين مخزن', N'Storekeeper', NULL, NULL, SYSUTCDATETIME()),
                    (4, N'موظف', N'Employee', NULL, NULL, SYSUTCDATETIME()),
                    (5, N'مندوب', N'Sales rep', NULL, NULL, SYSUTCDATETIME()),
                    (6, N'عميل', N'Customer', NULL, NULL, SYSUTCDATETIME()),
                    (7, N'سبّاك', N'Plumber', NULL, NULL, SYSUTCDATETIME());
                SET IDENTITY_INSERT [PermissionCategories] OFF;
                """);

            // «موظف HR» holds the Employees screen (contract §1.7). On an empty database these codes
            // don't exist yet: the seed creates them and adds them through SeedCategories.
            migrationBuilder.Sql("""
                INSERT INTO [CategoryPermissions] ([CategoryId], [PermissionId])
                SELECT 1, [Id] FROM [Permissions] WHERE [Code] LIKE N'HR.Employees.%';
                """);
        }

        /// <inheritdoc />
        /// <remarks>Schema only: permissions get their old module back by name only after a re-seed.</remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Permissions_PermissionScreens_ScreenId",
                table: "Permissions");

            migrationBuilder.DropTable(
                name: "CategoryPermissions");

            migrationBuilder.DropTable(
                name: "PermissionScreens");

            migrationBuilder.DropTable(
                name: "PermissionCategories");

            migrationBuilder.DropIndex(
                name: "IX_Permissions_ScreenId_Action",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "Action",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "IsSensitive",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "Modules");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "Modules");

            migrationBuilder.RenameColumn(
                name: "ScreenId",
                table: "Permissions",
                newName: "ModuleId");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Permissions",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Permissions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Permissions",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Modules",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Modules",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_ModuleId_Name",
                table: "Permissions",
                columns: new[] { "ModuleId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Modules_Name",
                table: "Modules",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Permissions_Modules_ModuleId",
                table: "Permissions",
                column: "ModuleId",
                principalTable: "Modules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
