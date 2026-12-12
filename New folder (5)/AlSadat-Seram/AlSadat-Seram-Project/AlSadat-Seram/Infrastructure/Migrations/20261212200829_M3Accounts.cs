using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M3Accounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChartOfAccounts_AccountCode",
                table: "Accounts");

            migrationBuilder.RenameColumn(
                name: "AccountName",
                table: "Accounts",
                newName: "NameAr");

            migrationBuilder.AlterColumn<string>(
                name: "NameAr",
                table: "Accounts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "AccountId",
                table: "Suppliers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CustodyAccountId",
                table: "Representatives",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccountId",
                table: "Distributors_MerchantsAndAgents",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "VatRate",
                table: "CompanyProfile",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 14m);

            migrationBuilder.AlterColumn<bool>(
                name: "IsSystemAccount",
                table: "Accounts",
                type: "bit",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AlterColumn<string>(
                name: "AccountCode",
                table: "Accounts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddColumn<string>(
                name: "CodeSortKey",
                table: "Accounts",
                type: "varchar(100)",
                unicode: false,
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Accounts",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "Accounts",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "Kind",
                table: "Accounts",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "Accounts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Accounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "Accounts",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            ReshapeSystemAccounts(migrationBuilder);
            FillSortKeysAndPartyLinks(migrationBuilder);

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_AccountId",
                table: "Suppliers",
                column: "AccountId",
                unique: true,
                filter: "[AccountId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Representatives_CustodyAccountId",
                table: "Representatives",
                column: "CustodyAccountId",
                unique: true,
                filter: "[CustodyAccountId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Distributors_MerchantsAndAgents_AccountId",
                table: "Distributors_MerchantsAndAgents",
                column: "AccountId",
                unique: true,
                filter: "[AccountId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CompanyProfile_VatRate",
                table: "CompanyProfile",
                sql: "[VatRate] >= 0 AND [VatRate] <= 100");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_CodeSortKey",
                table: "Accounts",
                column: "CodeSortKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_ParentAccountId",
                table: "Accounts",
                column: "ParentAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_SystemCode",
                table: "Accounts",
                column: "SystemCode",
                unique: true,
                filter: "[SystemCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChartOfAccounts_AccountCode",
                table: "Accounts",
                column: "AccountCode",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Accounts_ParentAccountId",
                table: "Accounts",
                column: "ParentAccountId",
                principalTable: "Accounts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Distributors_MerchantsAndAgents_Accounts_AccountId",
                table: "Distributors_MerchantsAndAgents",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Representatives_Accounts_CustodyAccountId",
                table: "Representatives",
                column: "CustodyAccountId",
                principalTable: "Accounts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Suppliers_Accounts_AccountId",
                table: "Suppliers",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Accounts_ParentAccountId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Distributors_MerchantsAndAgents_Accounts_AccountId",
                table: "Distributors_MerchantsAndAgents");

            migrationBuilder.DropForeignKey(
                name: "FK_Representatives_Accounts_CustodyAccountId",
                table: "Representatives");

            migrationBuilder.DropForeignKey(
                name: "FK_Suppliers_Accounts_AccountId",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "IX_Suppliers_AccountId",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "IX_Representatives_CustodyAccountId",
                table: "Representatives");

            migrationBuilder.DropIndex(
                name: "IX_Distributors_MerchantsAndAgents_AccountId",
                table: "Distributors_MerchantsAndAgents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CompanyProfile_VatRate",
                table: "CompanyProfile");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_CodeSortKey",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_ParentAccountId",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_SystemCode",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_ChartOfAccounts_AccountCode",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "CustodyAccountId",
                table: "Representatives");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Distributors_MerchantsAndAgents");

            migrationBuilder.DropColumn(
                name: "VatRate",
                table: "CompanyProfile");

            migrationBuilder.DropColumn(
                name: "CodeSortKey",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "Accounts");

            migrationBuilder.AlterColumn<bool>(
                name: "IsSystemAccount",
                table: "Accounts",
                type: "bit",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "AccountCode",
                table: "Accounts",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "NameAr",
                table: "Accounts",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.RenameColumn(
                name: "NameAr",
                table: "Accounts",
                newName: "AccountName");

            migrationBuilder.CreateIndex(
                name: "IX_ChartOfAccounts_AccountCode",
                table: "Accounts",
                column: "AccountCode");
        }
            /// <summary>
        /// Contract M3 §1.3 on a database seeded before M3: «النقدية والبنوك» becomes the parent of the old
        /// cash account (id kept, so its lines stay on it), «المدينون» is renamed «العملاء», and every old
        /// system account gets its English name. The new system accounts come from the seed (upsert by
        /// SystemCode). A new database has no rows yet, so nothing happens there.
        /// </summary>
        private static void ReshapeSystemAccounts(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM Accounts WHERE SystemCode = 20 AND AccountCode = N'1.1.1')
                   AND NOT EXISTS (SELECT 1 FROM Accounts WHERE SystemCode = 30)
                BEGIN
                    DECLARE @currentAssets int = (SELECT Id FROM Accounts WHERE SystemCode = 10);
                    UPDATE Accounts SET AccountCode = N'1.1.1.1', NameAr = N'الخزنة الرئيسية', Kind = 1 WHERE SystemCode = 20;
                    INSERT INTO Accounts (AccountCode, CodeSortKey, NameAr, NameEn, Type, Kind, ParentAccountId, IsLeaf, IsActive, IsSystemAccount, SystemCode, CreatedAt)
                    VALUES (N'1.1.1', '', N'النقدية والبنوك', N'Cash and banks', 0, 0, @currentAssets, 0, 1, 1, 30, SYSUTCDATETIME());
                    UPDATE Accounts SET ParentAccountId = SCOPE_IDENTITY() WHERE SystemCode = 20;
                END;

                UPDATE Accounts SET NameAr = N'العملاء' WHERE SystemCode = 11 AND NameAr = N'المدينون';

                UPDATE Accounts SET NameEn = CASE SystemCode
                    WHEN 1 THEN N'Assets' WHEN 2 THEN N'Liabilities' WHEN 3 THEN N'Equity' WHEN 4 THEN N'Income'
                    WHEN 5 THEN N'Expenses' WHEN 10 THEN N'Current assets' WHEN 11 THEN N'Customers'
                    WHEN 12 THEN N'Suppliers' WHEN 20 THEN N'Main treasury' WHEN 21 THEN N'Inventory'
                    WHEN 22 THEN N'Capital' WHEN 23 THEN N'Product sales' WHEN 24 THEN N'Salaries'
                    WHEN 25 THEN N'Cost of goods sold' ELSE NameEn END
                WHERE SystemCode IS NOT NULL AND NameEn IS NULL;

                UPDATE Accounts SET CreatedAt = SYSUTCDATETIME() WHERE CreatedAt = '0001-01-01';
                """);
        }

        /// <summary>
        /// Every account's <c>CodeSortKey</c> (each code segment padded to 4 digits, walked from the roots
        /// like <c>AccountCodes.SortKey</c>), then each customer's and supplier's <c>AccountId</c> from the
        /// old text link <c>Accounts.UserId</c> (contract M3 §1.2).
        /// </summary>
        private static void FillSortKeysAndPartyLinks(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                WITH Keys AS (
                    SELECT Id, CAST(RIGHT('0000' + AccountCode, 4) AS varchar(100)) AS SortKey
                    FROM Accounts WHERE ParentAccountId IS NULL
                    UNION ALL
                    SELECT a.Id, CAST(k.SortKey + '.' + RIGHT('0000' + RIGHT(a.AccountCode, CHARINDEX('.', REVERSE(a.AccountCode) + '.') - 1), 4) AS varchar(100))
                    FROM Accounts a JOIN Keys k ON a.ParentAccountId = k.Id
                )
                UPDATE a SET CodeSortKey = k.SortKey FROM Accounts a JOIN Keys k ON k.Id = a.Id;

                UPDATE d SET AccountId = linked.Id
                FROM Distributors_MerchantsAndAgents d
                CROSS APPLY (SELECT MIN(a.Id) AS Id FROM Accounts a
                             WHERE a.UserId = d.UserId AND a.ParentAccountId = (SELECT Id FROM Accounts WHERE SystemCode = 11)) linked
                WHERE linked.Id IS NOT NULL;

                UPDATE s SET AccountId = linked.Id
                FROM Suppliers s
                CROSS APPLY (SELECT MIN(a.Id) AS Id FROM Accounts a
                             WHERE a.UserId = CAST(s.Id AS nvarchar(450)) AND a.ParentAccountId = (SELECT Id FROM Accounts WHERE SystemCode = 12)) linked
                WHERE linked.Id IS NOT NULL;
                """);
        }
    }
}
