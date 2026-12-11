using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M2LeaveTypesAndHolidays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UpdateBy",
                table: "PublicHoliday",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdateAt",
                table: "PublicHoliday",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                table: "PublicHoliday",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "Date",
                table: "PublicHoliday",
                newName: "ToDate");

            migrationBuilder.RenameColumn(
                name: "UpdateBy",
                table: "LeaveType",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "UpdateAt",
                table: "LeaveType",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                table: "LeaveType",
                newName: "CreatedBy");

            migrationBuilder.AddColumn<DateOnly>(
                name: "FromDate",
                table: "PublicHoliday",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "PublicHoliday",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "PublicHoliday",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "AnnualDays",
                table: "LeaveType",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "LeaveType",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "LeaveType",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "LeaveType",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            // Contract M2 §1.4, §1.5: a name becomes the Arabic one, a deleted leave type becomes inactive, and
            // a holiday becomes a one-day range. Deleted holidays go: nothing points at them.
            migrationBuilder.Sql("""
                DELETE FROM [PublicHoliday] WHERE [IsDeleted] = 1;
                UPDATE [PublicHoliday] SET [NameAr] = LEFT(LTRIM(RTRIM([Name])), 200), [FromDate] = [ToDate];
                WITH copies AS (SELECT ROW_NUMBER() OVER (PARTITION BY [NameAr], [FromDate] ORDER BY [Id]) AS [Copy] FROM [PublicHoliday])
                DELETE FROM copies WHERE [Copy] > 1;

                UPDATE [LeaveType] SET [NameAr] = LEFT(LTRIM(RTRIM([Name])), 200), [IsActive] = IIF([IsDeleted] = 1, 0, 1);
                WITH copies AS (SELECT [Id], [NameAr], ROW_NUMBER() OVER (PARTITION BY [NameAr] ORDER BY [IsActive] DESC, [Id]) AS [Copy] FROM [LeaveType])
                UPDATE copies SET [NameAr] = CONCAT(LEFT([NameAr], 180), N' (', [Id], N')') WHERE [Copy] > 1;
                """);

            migrationBuilder.DropColumn(
                name: "DeleteBy",
                table: "PublicHoliday");

            migrationBuilder.DropColumn(
                name: "DeleteAt",
                table: "PublicHoliday");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "PublicHoliday");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "PublicHoliday");

            migrationBuilder.DropColumn(
                name: "DeleteBy",
                table: "LeaveType");

            migrationBuilder.DropColumn(
                name: "DeleteAt",
                table: "LeaveType");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "LeaveType");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "LeaveType");

            migrationBuilder.CreateIndex(
                name: "IX_PublicHoliday_NameAr_FromDate",
                table: "PublicHoliday",
                columns: new[] { "NameAr", "FromDate" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PublicHoliday_Range",
                table: "PublicHoliday",
                sql: "[ToDate] >= [FromDate]");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveType_NameAr",
                table: "LeaveType",
                column: "NameAr",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PublicHoliday_NameAr_FromDate",
                table: "PublicHoliday");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PublicHoliday_Range",
                table: "PublicHoliday");

            migrationBuilder.DropIndex(
                name: "IX_LeaveType_NameAr",
                table: "LeaveType");

            migrationBuilder.DropColumn(
                name: "FromDate",
                table: "PublicHoliday");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "PublicHoliday");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "PublicHoliday");

            migrationBuilder.DropColumn(
                name: "AnnualDays",
                table: "LeaveType");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "LeaveType");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "LeaveType");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "LeaveType");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "PublicHoliday",
                newName: "UpdateBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "PublicHoliday",
                newName: "UpdateAt");

            migrationBuilder.RenameColumn(
                name: "ToDate",
                table: "PublicHoliday",
                newName: "Date");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "PublicHoliday",
                newName: "CreateBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                table: "LeaveType",
                newName: "UpdateBy");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "LeaveType",
                newName: "UpdateAt");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "LeaveType",
                newName: "CreateBy");

            migrationBuilder.AddColumn<string>(
                name: "DeleteBy",
                table: "PublicHoliday",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeleteAt",
                table: "PublicHoliday",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "PublicHoliday",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "PublicHoliday",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DeleteBy",
                table: "LeaveType",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeleteAt",
                table: "LeaveType",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "LeaveType",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "LeaveType",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
