using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M4WarehouseKeepers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WarehouseKeepers",
                columns: table => new
                {
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarehouseKeepers", x => new { x.WarehouseId, x.UserId });
                    table.ForeignKey(
                        name: "FK_WarehouseKeepers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_WarehouseKeepers_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseKeepers_UserId",
                table: "WarehouseKeepers",
                column: "UserId");

            // Each warehouse's one keeper becomes the first of its keepers (D150).
            migrationBuilder.Sql(
                "INSERT INTO [WarehouseKeepers] ([WarehouseId], [UserId]) SELECT [Id], [KeeperUserId] FROM [Warehouses] WHERE [KeeperUserId] IS NOT NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_Warehouses_AspNetUsers_KeeperUserId",
                table: "Warehouses");

            migrationBuilder.DropIndex(
                name: "IX_Warehouses_KeeperUserId",
                table: "Warehouses");

            migrationBuilder.DropColumn(
                name: "KeeperUserId",
                table: "Warehouses");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KeeperUserId",
                table: "Warehouses",
                type: "nvarchar(450)",
                nullable: true);

            // A warehouse goes back to one keeper: the others are lost.
            migrationBuilder.Sql(
                "UPDATE w SET [KeeperUserId] = (SELECT MIN(k.[UserId]) FROM [WarehouseKeepers] k WHERE k.[WarehouseId] = w.[Id]) FROM [Warehouses] w;");

            migrationBuilder.DropTable(
                name: "WarehouseKeepers");

            migrationBuilder.CreateIndex(
                name: "IX_Warehouses_KeeperUserId",
                table: "Warehouses",
                column: "KeeperUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Warehouses_AspNetUsers_KeeperUserId",
                table: "Warehouses",
                column: "KeeperUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }
    }
}
