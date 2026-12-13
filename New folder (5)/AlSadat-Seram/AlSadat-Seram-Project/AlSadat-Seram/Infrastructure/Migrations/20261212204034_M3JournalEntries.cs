using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M3JournalEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // D113: every entry without a JE- number came from the old services and goes, with its
            // lines, the invoice links to it and any entry that reverses it. Down can't bring them back.
            migrationBuilder.Sql(@"
CREATE TABLE #OldEntries (Id int NOT NULL PRIMARY KEY);
INSERT INTO #OldEntries (Id) SELECT Id FROM journalEntries WHERE EntryNumber IS NULL;
INSERT INTO #OldEntries (Id)
    SELECT Id FROM journalEntries WHERE ReversalOfEntryId IN (SELECT Id FROM #OldEntries) AND Id NOT IN (SELECT Id FROM #OldEntries);
UPDATE SalesInvoices SET JournalEntryId = NULL WHERE JournalEntryId IN (SELECT Id FROM #OldEntries);
UPDATE SalesInvoices SET ReverseJournalEntryId = NULL WHERE ReverseJournalEntryId IN (SELECT Id FROM #OldEntries);
UPDATE PurchaseInvoice SET JournalEntryId = NULL WHERE JournalEntryId IN (SELECT Id FROM #OldEntries);
DELETE FROM journalEntriesDetails WHERE JournalEntryId IN (SELECT Id FROM #OldEntries);
UPDATE journalEntries SET ReversalOfEntryId = NULL WHERE Id IN (SELECT Id FROM #OldEntries);
DELETE FROM journalEntries WHERE Id IN (SELECT Id FROM #OldEntries);
DROP TABLE #OldEntries;");

            // IsPosted → Status: posted (true) → Posted (2), anything else → Draft (1).
            migrationBuilder.AddColumn<byte>(
                name: "Status",
                table: "journalEntries",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.Sql("UPDATE journalEntries SET Status = 2 WHERE IsPosted = 1;");

            migrationBuilder.DropColumn(
                name: "IsPosted",
                table: "journalEntries");

            migrationBuilder.RenameColumn(
                name: "PostedDate",
                table: "journalEntries",
                newName: "PostedAt");

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceNo",
                table: "journalEntries",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "EntryDate",
                table: "journalEntries",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddColumn<byte>(
                name: "ManualType",
                table: "journalEntries",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostedBy",
                table: "journalEntries",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "journalEntries",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_journalEntries_Status_EntryDate",
                table: "journalEntries",
                columns: new[] { "Status", "EntryDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_journalEntries_Status_EntryDate",
                table: "journalEntries");

            migrationBuilder.DropColumn(
                name: "ManualType",
                table: "journalEntries");

            migrationBuilder.DropColumn(
                name: "PostedBy",
                table: "journalEntries");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "journalEntries");

            migrationBuilder.AddColumn<bool>(
                name: "IsPosted",
                table: "journalEntries",
                type: "bit",
                nullable: true,
                defaultValue: true);

            migrationBuilder.Sql("UPDATE journalEntries SET IsPosted = CASE WHEN Status = 2 THEN 1 ELSE 0 END;");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "journalEntries");

            migrationBuilder.RenameColumn(
                name: "PostedAt",
                table: "journalEntries",
                newName: "PostedDate");

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceNo",
                table: "journalEntries",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "EntryDate",
                table: "journalEntries",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "date");

        }
    }
}
