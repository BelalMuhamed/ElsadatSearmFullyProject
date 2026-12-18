using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M4StockTransferRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StockTransferRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FromWarehouseId = table.Column<int>(type: "int", nullable: false),
                    ToWarehouseId = table.Column<int>(type: "int", nullable: false),
                    StockTransferId = table.Column<int>(type: "int", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockTransferRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockTransferRequests_StockTransfers_StockTransferId",
                        column: x => x.StockTransferId,
                        principalTable: "StockTransfers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StockTransferRequests_Warehouses_FromWarehouseId",
                        column: x => x.FromWarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StockTransferRequests_Warehouses_ToWarehouseId",
                        column: x => x.ToWarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StockTransferRequestLines",
                columns: table => new
                {
                    StockTransferRequestId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    ApprovedQuantity = table.Column<decimal>(type: "decimal(18,3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockTransferRequestLines", x => new { x.StockTransferRequestId, x.ProductId });
                    table.ForeignKey(
                        name: "FK_StockTransferRequestLines_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StockTransferRequestLines_StockTransferRequests_StockTransferRequestId",
                        column: x => x.StockTransferRequestId,
                        principalTable: "StockTransferRequests",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferRequestLines_ProductId",
                table: "StockTransferRequestLines",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferRequests_CreatedBy",
                table: "StockTransferRequests",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferRequests_FromWarehouseId",
                table: "StockTransferRequests",
                column: "FromWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferRequests_StockTransferId",
                table: "StockTransferRequests",
                column: "StockTransferId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransferRequests_ToWarehouseId",
                table: "StockTransferRequests",
                column: "ToWarehouseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockTransferRequestLines");

            migrationBuilder.DropTable(
                name: "StockTransferRequests");
        }
    }
}
