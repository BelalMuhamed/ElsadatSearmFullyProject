using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M5Loyalty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LoyaltyWallets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    PlumberId = table.Column<int>(type: "int", nullable: true),
                    Points = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyaltyWallets", x => x.Id);
                    table.CheckConstraint("CK_LoyaltyWallets_OneOwner", "([CustomerId] IS NOT NULL AND [PlumberId] IS NULL) OR ([CustomerId] IS NULL AND [PlumberId] IS NOT NULL)");
                    table.CheckConstraint("CK_LoyaltyWallets_Points", "[Points] >= 0");
                    table.ForeignKey(
                        name: "FK_LoyaltyWallets_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LoyaltyWallets_Plumbers_PlumberId",
                        column: x => x.PlumberId,
                        principalTable: "Plumbers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LoyaltyLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WalletId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<byte>(type: "tinyint", nullable: false),
                    Points = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    BalanceAfter = table.Column<int>(type: "int", nullable: true),
                    CounterpartWalletId = table.Column<int>(type: "int", nullable: true),
                    SourceType = table.Column<byte>(type: "tinyint", nullable: true),
                    SourceId = table.Column<int>(type: "int", nullable: true),
                    SourceNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SettledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyaltyLedgerEntries", x => x.Id);
                    table.CheckConstraint("CK_LoyaltyLedgerEntries_Points", "[Points] <> 0");
                    table.ForeignKey(
                        name: "FK_LoyaltyLedgerEntries_LoyaltyWallets_CounterpartWalletId",
                        column: x => x.CounterpartWalletId,
                        principalTable: "LoyaltyWallets",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LoyaltyLedgerEntries_LoyaltyWallets_WalletId",
                        column: x => x.WalletId,
                        principalTable: "LoyaltyWallets",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyLedgerEntries_CounterpartWalletId",
                table: "LoyaltyLedgerEntries",
                column: "CounterpartWalletId");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyLedgerEntries_SourceType_SourceId",
                table: "LoyaltyLedgerEntries",
                columns: new[] { "SourceType", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyLedgerEntries_WalletId_Status_SettledAt_Id",
                table: "LoyaltyLedgerEntries",
                columns: new[] { "WalletId", "Status", "SettledAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyWallets_CustomerId",
                table: "LoyaltyWallets",
                column: "CustomerId",
                unique: true,
                filter: "[CustomerId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyWallets_PlumberId",
                table: "LoyaltyWallets",
                column: "PlumberId",
                unique: true,
                filter: "[PlumberId] IS NOT NULL");

            // Customers added since M5-S2 have no wallet yet; from here on it is created with its owner.
            migrationBuilder.Sql("""
                INSERT INTO [LoyaltyWallets] ([CustomerId]) SELECT [Id] FROM [Customers];
                INSERT INTO [LoyaltyWallets] ([PlumberId]) SELECT [Id] FROM [Plumbers];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LoyaltyLedgerEntries");

            migrationBuilder.DropTable(
                name: "LoyaltyWallets");
        }
    }
}
