using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M5Plumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The old rows are not converted (D0: no live data). Stop before dropping anything if there are any.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Plumbers]) OR EXISTS (SELECT 1 FROM [PointTransactions]) OR EXISTS (SELECT 1 FROM [Previews])
                    THROW 50000, 'M5Plumbers: the old plumbers, point transactions and previews tables must be empty.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Plumbers_City_cityId",
                table: "Plumbers");

            migrationBuilder.DropForeignKey(
                name: "FK_Previews_AspNetUsers_ApplicationUserId1",
                table: "Previews");

            migrationBuilder.DropForeignKey(
                name: "FK_Previews_AspNetUsers_PlumberID",
                table: "Previews");

            migrationBuilder.DropTable(
                name: "PointTransactions");

            migrationBuilder.DropIndex(
                name: "IX_Previews_ApplicationUserId1",
                table: "Previews");

            migrationBuilder.DropIndex(
                name: "IX_Plumbers_IsDeleted",
                table: "Plumbers");

            migrationBuilder.DropIndex(
                name: "IX_Plumbers_LicenseNumber_ActiveUnique",
                table: "Plumbers");

            migrationBuilder.DropIndex(
                name: "IX_Plumbers_phoneNumbers",
                table: "Plumbers");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId1",
                table: "Previews");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Plumbers");

            migrationBuilder.DropColumn(
                name: "phoneNumbers",
                table: "Plumbers");

            migrationBuilder.RenameColumn(
                name: "PlumberID",
                table: "Previews",
                newName: "PlumberId");

            migrationBuilder.RenameIndex(
                name: "IX_Previews_PlumberID",
                table: "Previews",
                newName: "IX_Previews_PlumberId");

            migrationBuilder.RenameColumn(
                name: "cityId",
                table: "Plumbers",
                newName: "CityId");

            migrationBuilder.RenameColumn(
                name: "address",
                table: "Plumbers",
                newName: "Address");

            migrationBuilder.RenameIndex(
                name: "IX_Plumbers_cityId",
                table: "Plumbers",
                newName: "IX_Plumbers_CityId");

            migrationBuilder.AlterColumn<int>(
                name: "PlumberId",
                table: "Previews",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Plumbers",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "Plumbers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Plumbers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "Plumbers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Plumbers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "Plumbers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Plumbers",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Plumbers_LicenseNumber",
                table: "Plumbers",
                column: "LicenseNumber",
                unique: true,
                filter: "[LicenseNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Plumbers_Phone",
                table: "Plumbers",
                column: "Phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Plumbers_UserId",
                table: "Plumbers",
                column: "UserId",
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Plumbers_AspNetUsers_UserId",
                table: "Plumbers",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Plumbers_City_CityId",
                table: "Plumbers",
                column: "CityId",
                principalTable: "City",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Previews_Plumbers_PlumberId",
                table: "Previews",
                column: "PlumberId",
                principalTable: "Plumbers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Plumbers_AspNetUsers_UserId",
                table: "Plumbers");

            migrationBuilder.DropForeignKey(
                name: "FK_Plumbers_City_CityId",
                table: "Plumbers");

            migrationBuilder.DropForeignKey(
                name: "FK_Previews_Plumbers_PlumberId",
                table: "Previews");

            migrationBuilder.DropIndex(
                name: "IX_Plumbers_LicenseNumber",
                table: "Plumbers");

            migrationBuilder.DropIndex(
                name: "IX_Plumbers_Phone",
                table: "Plumbers");

            migrationBuilder.DropIndex(
                name: "IX_Plumbers_UserId",
                table: "Plumbers");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Plumbers");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Plumbers");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Plumbers");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "Plumbers");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Plumbers");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "Plumbers");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Plumbers");

            migrationBuilder.RenameColumn(
                name: "PlumberId",
                table: "Previews",
                newName: "PlumberID");

            migrationBuilder.RenameIndex(
                name: "IX_Previews_PlumberId",
                table: "Previews",
                newName: "IX_Previews_PlumberID");

            migrationBuilder.RenameColumn(
                name: "CityId",
                table: "Plumbers",
                newName: "cityId");

            migrationBuilder.RenameColumn(
                name: "Address",
                table: "Plumbers",
                newName: "address");

            migrationBuilder.RenameIndex(
                name: "IX_Plumbers_CityId",
                table: "Plumbers",
                newName: "IX_Plumbers_cityId");

            migrationBuilder.AlterColumn<string>(
                name: "PlumberID",
                table: "Previews",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "ApplicationUserId1",
                table: "Previews",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Plumbers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "phoneNumbers",
                table: "Plumbers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "PointTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PreviewId = table.Column<int>(type: "int", nullable: true),
                    ReceverId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SenderId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TotalPoints = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PointTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PointTransactions_AspNetUsers_ReceverId",
                        column: x => x.ReceverId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PointTransactions_AspNetUsers_SenderId",
                        column: x => x.SenderId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PointTransactions_Previews_PreviewId",
                        column: x => x.PreviewId,
                        principalTable: "Previews",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Previews_ApplicationUserId1",
                table: "Previews",
                column: "ApplicationUserId1");

            migrationBuilder.CreateIndex(
                name: "IX_Plumbers_IsDeleted",
                table: "Plumbers",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Plumbers_LicenseNumber_ActiveUnique",
                table: "Plumbers",
                column: "LicenseNumber",
                unique: true,
                filter: "[LicenseNumber] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Plumbers_phoneNumbers",
                table: "Plumbers",
                column: "phoneNumbers");

            migrationBuilder.CreateIndex(
                name: "IX_PointTransactions_PreviewId",
                table: "PointTransactions",
                column: "PreviewId");

            migrationBuilder.CreateIndex(
                name: "IX_PointTransactions_ReceverId",
                table: "PointTransactions",
                column: "ReceverId");

            migrationBuilder.CreateIndex(
                name: "IX_PointTransactions_SenderId",
                table: "PointTransactions",
                column: "SenderId");

            migrationBuilder.AddForeignKey(
                name: "FK_Plumbers_City_cityId",
                table: "Plumbers",
                column: "cityId",
                principalTable: "City",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Previews_AspNetUsers_ApplicationUserId1",
                table: "Previews",
                column: "ApplicationUserId1",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Previews_AspNetUsers_PlumberID",
                table: "Previews",
                column: "PlumberID",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
