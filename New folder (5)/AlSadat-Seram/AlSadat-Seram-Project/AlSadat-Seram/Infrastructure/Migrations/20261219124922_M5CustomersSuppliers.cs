using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M5CustomersSuppliers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The old rows are not converted (D0: no live data). Stop before dropping anything if there are any.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Distributors_MerchantsAndAgents]) OR EXISTS (SELECT 1 FROM [Suppliers])
                   OR EXISTS (SELECT 1 FROM [SalesInvoices]) OR EXISTS (SELECT 1 FROM [Previews])
                    THROW 50000, 'M5CustomersSuppliers: the old customers, suppliers, sales invoices and previews tables must be empty.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Previews_AspNetUsers_ApplicationUserId2",
                table: "Previews");

            migrationBuilder.DropForeignKey(
                name: "FK_Previews_AspNetUsers_MerchantID",
                table: "Previews");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoices_AspNetUsers_DistributorID",
                table: "SalesInvoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Suppliers_City_cityId",
                table: "Suppliers");

            migrationBuilder.DropTable(
                name: "Distributors_MerchantsAndAgents");

            migrationBuilder.DropIndex(
                name: "IX_Suppliers_AccountId",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "IX_Suppliers_IsDeleted",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "IX_Suppliers_phoneNumbers",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoices_DistributorID",
                table: "SalesInvoices");

            migrationBuilder.DropIndex(
                name: "IX_Previews_ApplicationUserId2",
                table: "Previews");

            migrationBuilder.DropIndex(
                name: "IX_Previews_MerchantID",
                table: "Previews");

            migrationBuilder.DropIndex(
                name: "IX_journalEntriesDetails_AccountId",
                table: "journalEntriesDetails");

            migrationBuilder.DropIndex(
                name: "IX_ChartOfAccounts_UserId",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "phoneNumbers",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "DistributorID",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId2",
                table: "Previews");

            migrationBuilder.DropColumn(
                name: "MerchantID",
                table: "Previews");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Accounts");

            migrationBuilder.RenameColumn(
                name: "cityId",
                table: "Suppliers",
                newName: "CityId");

            migrationBuilder.RenameColumn(
                name: "address",
                table: "Suppliers",
                newName: "Address");

            migrationBuilder.RenameIndex(
                name: "IX_Suppliers_cityId",
                table: "Suppliers",
                newName: "IX_Suppliers_CityId");

            migrationBuilder.AlterColumn<int>(
                name: "AccountId",
                table: "Suppliers",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Suppliers",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "Suppliers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Suppliers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "Suppliers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Suppliers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "Suppliers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "SalesInvoices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "Previews",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<byte>(type: "tinyint", nullable: false),
                    FirstDiscount = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    SecondDiscount = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    ThirdDiscount = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                    table.CheckConstraint("CK_Customers_Discounts", "[FirstDiscount] BETWEEN 0 AND 100 AND [SecondDiscount] BETWEEN 0 AND 100 AND [ThirdDiscount] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_Customers_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Customers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_AccountId",
                table: "Suppliers",
                column: "AccountId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_Phone",
                table: "Suppliers",
                column: "Phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoices_CustomerId",
                table: "SalesInvoices",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Previews_CustomerId",
                table: "Previews",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_journalEntriesDetails_AccountId",
                table: "journalEntriesDetails",
                column: "AccountId")
                .Annotation("SqlServer:Include", new[] { "JournalEntryId", "Debit", "Credit" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_AccountId",
                table: "Customers",
                column: "AccountId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_UserId",
                table: "Customers",
                column: "UserId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Previews_Customers_CustomerId",
                table: "Previews",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoices_Customers_CustomerId",
                table: "SalesInvoices",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Suppliers_City_CityId",
                table: "Suppliers",
                column: "CityId",
                principalTable: "City",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Previews_Customers_CustomerId",
                table: "Previews");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoices_Customers_CustomerId",
                table: "SalesInvoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Suppliers_City_CityId",
                table: "Suppliers");

            migrationBuilder.DropTable(
                name: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Suppliers_AccountId",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "IX_Suppliers_Phone",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoices_CustomerId",
                table: "SalesInvoices");

            migrationBuilder.DropIndex(
                name: "IX_Previews_CustomerId",
                table: "Previews");

            migrationBuilder.DropIndex(
                name: "IX_journalEntriesDetails_AccountId",
                table: "journalEntriesDetails");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "Previews");

            migrationBuilder.RenameColumn(
                name: "CityId",
                table: "Suppliers",
                newName: "cityId");

            migrationBuilder.RenameColumn(
                name: "Address",
                table: "Suppliers",
                newName: "address");

            migrationBuilder.RenameIndex(
                name: "IX_Suppliers_CityId",
                table: "Suppliers",
                newName: "IX_Suppliers_cityId");

            migrationBuilder.AlterColumn<int>(
                name: "AccountId",
                table: "Suppliers",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Suppliers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "phoneNumbers",
                table: "Suppliers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DistributorID",
                table: "SalesInvoices",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ApplicationUserId2",
                table: "Previews",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MerchantID",
                table: "Previews",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Accounts",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Distributors_MerchantsAndAgents",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: true),
                    Balance = table.Column<int>(type: "int", nullable: false),
                    CashBalance = table.Column<decimal>(type: "money", nullable: true),
                    FirstSpecialDiscount = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Indebtedness = table.Column<decimal>(type: "money", nullable: true),
                    SecondSpecialDiscount = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    ThirdSpecialDiscount = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Type = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Distributors_MerchantsAndAgents", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_Distributors_MerchantsAndAgents_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Distributors_MerchantsAndAgents_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_AccountId",
                table: "Suppliers",
                column: "AccountId",
                unique: true,
                filter: "[AccountId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_IsDeleted",
                table: "Suppliers",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_phoneNumbers",
                table: "Suppliers",
                column: "phoneNumbers");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoices_DistributorID",
                table: "SalesInvoices",
                column: "DistributorID");

            migrationBuilder.CreateIndex(
                name: "IX_Previews_ApplicationUserId2",
                table: "Previews",
                column: "ApplicationUserId2");

            migrationBuilder.CreateIndex(
                name: "IX_Previews_MerchantID",
                table: "Previews",
                column: "MerchantID");

            migrationBuilder.CreateIndex(
                name: "IX_journalEntriesDetails_AccountId",
                table: "journalEntriesDetails",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ChartOfAccounts_UserId",
                table: "Accounts",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Distributors_MerchantsAndAgents_AccountId",
                table: "Distributors_MerchantsAndAgents",
                column: "AccountId",
                unique: true,
                filter: "[AccountId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Previews_AspNetUsers_ApplicationUserId2",
                table: "Previews",
                column: "ApplicationUserId2",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Previews_AspNetUsers_MerchantID",
                table: "Previews",
                column: "MerchantID",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoices_AspNetUsers_DistributorID",
                table: "SalesInvoices",
                column: "DistributorID",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Suppliers_City_cityId",
                table: "Suppliers",
                column: "cityId",
                principalTable: "City",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
