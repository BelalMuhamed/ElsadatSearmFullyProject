using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M1UsersWithoutRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // M1-S2 (contract M1 §1.1, §1.7, D63, D69): the user's type, status, super admin flag and
            // category become columns, filled from the old roles and claims; then the roles go.
            migrationBuilder.AddColumn<bool>(
                name: "IsSuperAdmin",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLoginAt",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "LastLoginClient",
                table: "AspNetUsers",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PermissionCategoryId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "Status",
                table: "AspNetUsers",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.AddColumn<DateTime>(
                name: "SuspendedAt",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SuspendedBy",
                table: "AspNetUsers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SuspendedReason",
                table: "AspNetUsers",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "UserType",
                table: "AspNetUsers",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_PermissionCategoryId",
                table: "AspNetUsers",
                column: "PermissionCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_UserType_Status",
                table: "AspNetUsers",
                columns: new[] { "UserType", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_PermissionCategories_PermissionCategoryId",
                table: "AspNetUsers",
                column: "PermissionCategoryId",
                principalTable: "PermissionCategories",
                principalColumn: "Id");

            // UserType from the role (contract §1.7): Representative 2, Merchant/Distributor/Agent 3
            // (Customer), Plumber 4; everyone else stays Employee 1 (the column default).
            migrationBuilder.Sql("""
                UPDATE u SET [UserType] = CASE r.[NormalizedName]
                    WHEN N'REPRESENTATIVE' THEN 2
                    WHEN N'MERCHANT' THEN 3 WHEN N'DISTRIBUTOR' THEN 3 WHEN N'AGENT' THEN 3
                    WHEN N'PLUMBER' THEN 4
                    ELSE 1 END
                FROM [AspNetUsers] u
                JOIN [AspNetUserRoles] ur ON ur.[UserId] = u.[Id]
                JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId];
                """);

            // Admin → IsSuperAdmin with no category (D63).
            migrationBuilder.Sql("""
                UPDATE u SET [IsSuperAdmin] = 1
                FROM [AspNetUsers] u
                JOIN [AspNetUserRoles] ur ON ur.[UserId] = u.[Id]
                JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
                WHERE r.[NormalizedName] = N'ADMIN';
                """);

            // Everyone else goes on the category made from their role (ids of SeedPermissionCategory:
            // HrEmployee 1, Accountant 2, Storekeeper 3, Employee 4, Representative 5, Customer 6,
            // Plumber 7). A user with no role is an employee.
            migrationBuilder.Sql("""
                UPDATE u SET [PermissionCategoryId] = CASE r.[NormalizedName]
                    WHEN N'HR' THEN 1
                    WHEN N'ACCOUNTANT' THEN 2
                    WHEN N'STOCKMANAGER' THEN 3
                    WHEN N'REPRESENTATIVE' THEN 5
                    WHEN N'MERCHANT' THEN 6 WHEN N'DISTRIBUTOR' THEN 6 WHEN N'AGENT' THEN 6
                    WHEN N'PLUMBER' THEN 7
                    ELSE 4 END
                FROM [AspNetUsers] u
                LEFT JOIN [AspNetUserRoles] ur ON ur.[UserId] = u.[Id]
                LEFT JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
                WHERE u.[IsSuperAdmin] = 0;
                """);

            // D17: the «must change password» claim becomes the column.
            migrationBuilder.Sql("""
                UPDATE u SET [MustChangePassword] = 1
                FROM [AspNetUsers] u
                WHERE EXISTS (SELECT 1 FROM [AspNetUserClaims] c
                              WHERE c.[UserId] = u.[Id] AND c.[ClaimType] = N'must_change_password' AND c.[ClaimValue] = N'true');
                DELETE FROM [AspNetUserClaims] WHERE [ClaimType] = N'must_change_password';
                """);

            // Seed fix: the demo user «Hr» was stored as "H.R", so signing in as «Hr» found nobody.
            migrationBuilder.Sql("UPDATE [AspNetUsers] SET [NormalizedUserName] = N'HR' WHERE [NormalizedUserName] = N'H.R';");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetRoles");
        }

        /// <inheritdoc />
        /// <remarks>Schema only: the roles come back empty.</remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_PermissionCategories_PermissionCategoryId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_PermissionCategoryId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_UserType_Status",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IsSuperAdmin",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LastLoginAt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LastLoginClient",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PermissionCategoryId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "SuspendedAt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "SuspendedBy",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "SuspendedReason",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "UserType",
                table: "AspNetUsers");

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreateBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_UserId",
                table: "AspNetUserRoles",
                column: "UserId",
                unique: true);
        }
    }
}
