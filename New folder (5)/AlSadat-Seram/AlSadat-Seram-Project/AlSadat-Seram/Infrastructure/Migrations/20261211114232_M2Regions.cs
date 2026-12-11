using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M2Regions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_City_GovernrateId",
                table: "City");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Governrate",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "Governrate",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Governrate",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "Governrate",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "Governrate",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Governrate",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "Governrate",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "City",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                table: "City",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "City",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "City",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "City",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "City",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "City",
                type: "nvarchar(max)",
                nullable: true);

            // Contract M2 §1.2 (D101): the old English names become the two names, the missing
            // governorates and cities are added, and every row keeps its Id, so people stay on their
            // cities. Nothing on a new database: DbInitializer seeds it after the migrations.
            migrationBuilder.Sql("""
                UPDATE [Governrate] SET [NameAr] = LEFT(LTRIM(RTRIM([Name])), 200);
                UPDATE [City] SET [NameAr] = LEFT(LTRIM(RTRIM([Name])), 200);

                IF EXISTS (SELECT 1 FROM [Governrate])
                BEGIN
                    DECLARE @governorates TABLE ([OldName] nvarchar(200), [NameAr] nvarchar(200), [NameEn] nvarchar(200));
                    INSERT INTO @governorates VALUES
                    (N'Cairo', N'القاهرة', N'Cairo'),
                    (N'Giza', N'الجيزة', N'Giza'),
                    (N'Alexandria', N'الإسكندرية', N'Alexandria'),
                    (N'Dakahlia', N'الدقهلية', N'Dakahlia'),
                    (N'Sharqia', N'الشرقية', N'Sharqia'),
                    (N'Qalyubia', N'القليوبية', N'Qalyubia'),
                    (N'Gharbia', N'الغربية', N'Gharbia'),
                    (N'Monufia', N'المنوفية', N'Menoufia'),
                    (N'Beheira', N'البحيرة', N'Beheira'),
                    (N'Kafr El Sheikh', N'كفر الشيخ', N'Kafr El Sheikh'),
                    (N'Damietta', N'دمياط', N'Damietta'),
                    (N'Port Said', N'بورسعيد', N'Port Said'),
                    (N'Ismailia', N'الإسماعيلية', N'Ismailia'),
                    (N'Suez', N'السويس', N'Suez'),
                    (N'Fayoum', N'الفيوم', N'Fayoum'),
                    (N'Beni Suef', N'بني سويف', N'Beni Suef'),
                    (N'Minya', N'المنيا', N'Minya'),
                    (N'Assiut', N'أسيوط', N'Assiut'),
                    (N'Sohag', N'سوهاج', N'Sohag'),
                    (N'Qena', N'قنا', N'Qena'),
                    (N'Luxor', N'الأقصر', N'Luxor'),
                    (N'Aswan', N'أسوان', N'Aswan'),
                    (N'Red Sea', N'البحر الأحمر', N'Red Sea'),
                    (N'North Sinai', N'شمال سيناء', N'North Sinai'),
                    (N'South Sinai', N'جنوب سيناء', N'South Sinai'),
                    (N'Matrouh', N'مطروح', N'Matrouh'),
                    (N'New Valley', N'الوادي الجديد', N'New Valley');

                    DECLARE @cities TABLE ([GovernorateAr] nvarchar(200), [OldName] nvarchar(200), [NameAr] nvarchar(200), [NameEn] nvarchar(200));
                    INSERT INTO @cities VALUES
                    (N'القاهرة', N'Nasr City', N'مدينة نصر', N'Nasr City'),
                    (N'القاهرة', N'Heliopolis', N'مصر الجديدة', N'Heliopolis'),
                    (N'القاهرة', N'Maadi', N'المعادي', N'Maadi'),
                    (N'القاهرة', N'Shubra', N'شبرا', N'Shubra'),
                    (N'القاهرة', N'Downtown Cairo', N'وسط البلد', N'Downtown Cairo'),
                    (N'الجيزة', N'6th of October', N'6 أكتوبر', N'6th of October'),
                    (N'الجيزة', N'Sheikh Zayed', N'الشيخ زايد', N'Sheikh Zayed'),
                    (N'الجيزة', N'Dokki', N'الدقي', N'Dokki'),
                    (N'الجيزة', N'Mohandessin', N'المهندسين', N'Mohandessin'),
                    (N'الجيزة', N'Haram', N'الهرم', N'Haram'),
                    (N'الإسكندرية', N'Smouha', N'سموحة', N'Smouha'),
                    (N'الإسكندرية', N'Sidi Gaber', N'سيدي جابر', N'Sidi Gaber'),
                    (N'الإسكندرية', N'Miami', N'ميامي', N'Miami'),
                    (N'الإسكندرية', N'Montaza', N'المنتزه', N'Montaza'),
                    (N'الإسكندرية', N'Bolkly', N'بولكلي', N'Bolkly'),
                    (N'الدقهلية', N'Mansoura', N'المنصورة', N'Mansoura'),
                    (N'الدقهلية', N'Talkha', N'طلخا', N'Talkha'),
                    (N'الدقهلية', N'Mit Ghamr', N'ميت غمر', N'Mit Ghamr'),
                    (N'الشرقية', N'Zagazig', N'الزقازيق', N'Zagazig'),
                    (N'الشرقية', N'10th of Ramadan', N'العاشر من رمضان', N'10th of Ramadan'),
                    (N'الشرقية', N'Faqous', N'فاقوس', N'Faqous'),
                    (N'القليوبية', N'Banha', N'بنها', N'Banha'),
                    (N'القليوبية', N'Shubra El Kheima', N'شبرا الخيمة', N'Shubra El Kheima'),
                    (N'القليوبية', N'Qalyub', N'قليوب', N'Qalyub'),
                    (N'الغربية', N'Tanta', N'طنطا', N'Tanta'),
                    (N'الغربية', N'El Mahalla El Kubra', N'المحلة الكبرى', N'El Mahalla El Kubra'),
                    (N'الغربية', N'Kafr El Zayat', N'كفر الزيات', N'Kafr El Zayat'),
                    (N'الغربية', N'Zefta', N'زفتى', N'Zefta'),
                    (N'الغربية', N'El Santa', N'السنطة', N'El Santa'),
                    (N'الغربية', N'Samannoud', N'سمنود', N'Samannoud'),
                    (N'المنوفية', N'Shebin El Kom', N'شبين الكوم', N'Shebin El Kom'),
                    (N'المنوفية', N'Menouf', N'منوف', N'Menouf'),
                    (N'المنوفية', N'Ashmoun', N'أشمون', N'Ashmoun'),
                    (N'المنوفية', N'Sadat City', N'مدينة السادات', N'Sadat City'),
                    (N'البحيرة', N'Damanhur', N'دمنهور', N'Damanhur'),
                    (N'البحيرة', N'Kafr El Dawwar', N'كفر الدوار', N'Kafr El Dawwar'),
                    (N'البحيرة', N'Rosetta', N'رشيد', N'Rosetta'),
                    (N'كفر الشيخ', N'Kafr El Sheikh', N'كفر الشيخ', N'Kafr El Sheikh'),
                    (N'كفر الشيخ', N'Desouk', N'دسوق', N'Desouk'),
                    (N'كفر الشيخ', N'Bila', N'بيلا', N'Bila'),
                    (N'دمياط', N'Damietta', N'دمياط', N'Damietta'),
                    (N'دمياط', N'New Damietta', N'دمياط الجديدة', N'New Damietta'),
                    (N'دمياط', N'Ras El Bar', N'رأس البر', N'Ras El Bar'),
                    (N'بورسعيد', N'Port Said', N'بورسعيد', N'Port Said'),
                    (N'بورسعيد', N'Port Fouad', N'بورفؤاد', N'Port Fouad'),
                    (N'الإسماعيلية', N'Ismailia City', N'الإسماعيلية', N'Ismailia'),
                    (N'الإسماعيلية', N'Fayed', N'فايد', N'Fayed'),
                    (N'الإسماعيلية', N'Qantara', N'القنطرة', N'Qantara'),
                    (N'السويس', N'Suez City', N'السويس', N'Suez'),
                    (N'السويس', N'Ataqa', N'عتاقة', N'Ataqa'),
                    (N'السويس', N'Arbaeen', N'الأربعين', N'Arbaeen'),
                    (N'الفيوم', N'Fayoum City', N'الفيوم', N'Fayoum'),
                    (N'الفيوم', N'Tamiya', N'طامية', N'Tamiya'),
                    (N'الفيوم', N'Sinnuris', N'سنورس', N'Sinnuris'),
                    (N'بني سويف', N'Beni Suef City', N'بني سويف', N'Beni Suef'),
                    (N'بني سويف', N'Nasser', N'ناصر', N'Nasser'),
                    (N'بني سويف', N'Ehnasia', N'إهناسيا', N'Ehnasia'),
                    (N'المنيا', N'Minya City', N'المنيا', N'Minya'),
                    (N'المنيا', N'Maghagha', N'مغاغة', N'Maghagha'),
                    (N'المنيا', N'Beni Mazar', N'بني مزار', N'Beni Mazar'),
                    (N'أسيوط', N'Assiut City', N'أسيوط', N'Assiut'),
                    (N'أسيوط', N'Dayrut', N'ديروط', N'Dayrut'),
                    (N'أسيوط', N'Abnoub', N'أبنوب', N'Abnoub'),
                    (N'سوهاج', N'Sohag City', N'سوهاج', N'Sohag'),
                    (N'سوهاج', N'Akhmim', N'أخميم', N'Akhmim'),
                    (N'سوهاج', N'Girga', N'جرجا', N'Girga'),
                    (N'قنا', N'Qena City', N'قنا', N'Qena'),
                    (N'قنا', N'Nag Hammadi', N'نجع حمادي', N'Nag Hammadi'),
                    (N'قنا', N'Dishna', N'دشنا', N'Dishna'),
                    (N'الأقصر', N'Luxor City', N'الأقصر', N'Luxor'),
                    (N'الأقصر', N'Karnak', N'الكرنك', N'Karnak'),
                    (N'الأقصر', N'Esna', N'إسنا', N'Esna'),
                    (N'أسوان', N'Aswan City', N'أسوان', N'Aswan'),
                    (N'أسوان', N'Kom Ombo', N'كوم أمبو', N'Kom Ombo'),
                    (N'أسوان', N'Edfu', N'إدفو', N'Edfu'),
                    (N'البحر الأحمر', N'Hurghada', N'الغردقة', N'Hurghada'),
                    (N'البحر الأحمر', N'Safaga', N'سفاجا', N'Safaga'),
                    (N'البحر الأحمر', N'El Quseir', N'القصير', N'El Quseir'),
                    (N'شمال سيناء', N'Arish', N'العريش', N'Arish'),
                    (N'شمال سيناء', N'Sheikh Zuweid', N'الشيخ زويد', N'Sheikh Zuweid'),
                    (N'شمال سيناء', N'Rafah', N'رفح', N'Rafah'),
                    (N'جنوب سيناء', N'Sharm El Sheikh', N'شرم الشيخ', N'Sharm El Sheikh'),
                    (N'جنوب سيناء', N'Dahab', N'دهب', N'Dahab'),
                    (N'جنوب سيناء', N'Nuweiba', N'نويبع', N'Nuweiba'),
                    (N'مطروح', N'Marsa Matrouh', N'مرسى مطروح', N'Marsa Matrouh'),
                    (N'مطروح', N'El Hamam', N'الحمام', N'El Hamam'),
                    (N'مطروح', N'El Alamein', N'العلمين', N'El Alamein'),
                    (N'الوادي الجديد', N'Kharga', N'الخارجة', N'Kharga'),
                    (N'الوادي الجديد', N'Dakhla', N'الداخلة', N'Dakhla'),
                    (N'الوادي الجديد', N'Farafra', N'الفرافرة', N'Farafra');

                    UPDATE g SET [NameAr] = s.[NameAr], [NameEn] = s.[NameEn]
                    FROM [Governrate] g
                    JOIN @governorates s ON g.[NameAr] IN (s.[OldName], s.[NameAr]);

                    UPDATE c SET [NameAr] = s.[NameAr], [NameEn] = s.[NameEn]
                    FROM [City] c
                    JOIN [Governrate] g ON g.[Id] = c.[GovernrateId]
                    JOIN @cities s ON s.[GovernorateAr] = g.[NameAr] AND c.[NameAr] IN (s.[OldName], s.[NameAr]);

                    -- The old screens let a name repeat; the Id tells the copies apart, for the unique indexes below.
                    WITH copies AS (SELECT [Id], [NameAr], ROW_NUMBER() OVER (PARTITION BY [NameAr] ORDER BY [Id]) AS [Copy] FROM [Governrate])
                    UPDATE copies SET [NameAr] = CONCAT(LEFT([NameAr], 180), N' (', [Id], N')') WHERE [Copy] > 1;
                    WITH copies AS (SELECT [Id], [NameAr], ROW_NUMBER() OVER (PARTITION BY [GovernrateId], [NameAr] ORDER BY [Id]) AS [Copy] FROM [City])
                    UPDATE copies SET [NameAr] = CONCAT(LEFT([NameAr], 180), N' (', [Id], N')') WHERE [Copy] > 1;

                    INSERT INTO [Governrate] ([Name], [NameAr], [NameEn], [IsActive], [CreatedAt])
                    SELECT s.[NameEn], s.[NameAr], s.[NameEn], 1, SYSUTCDATETIME()
                    FROM @governorates s
                    WHERE NOT EXISTS (SELECT 1 FROM [Governrate] g WHERE g.[NameAr] = s.[NameAr]);

                    INSERT INTO [City] ([Name], [GovernrateId], [NameAr], [NameEn], [IsActive], [CreatedAt])
                    SELECT s.[NameEn], g.[Id], s.[NameAr], s.[NameEn], 1, SYSUTCDATETIME()
                    FROM @cities s
                    JOIN [Governrate] g ON g.[NameAr] = s.[GovernorateAr]
                    WHERE NOT EXISTS (SELECT 1 FROM [City] c WHERE c.[GovernrateId] = g.[Id] AND c.[NameAr] = s.[NameAr]);
                END
                """);

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Governrate");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "City");

            migrationBuilder.CreateIndex(
                name: "IX_Governrate_NameAr",
                table: "Governrate",
                column: "NameAr",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_City_GovernrateId_NameAr",
                table: "City",
                columns: new[] { "GovernrateId", "NameAr" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Governrate",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "City",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE [Governrate] SET [Name] = COALESCE([NameEn], [NameAr]);
                UPDATE [City] SET [Name] = COALESCE([NameEn], [NameAr]);
                """);

            migrationBuilder.DropIndex(
                name: "IX_Governrate_NameAr",
                table: "Governrate");

            migrationBuilder.DropIndex(
                name: "IX_City_GovernrateId_NameAr",
                table: "City");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Governrate");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "Governrate");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Governrate");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "Governrate");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "Governrate");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Governrate");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "Governrate");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "City");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "City");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "City");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "City");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "City");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "City");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "City");

            migrationBuilder.CreateIndex(
                name: "IX_City_GovernrateId",
                table: "City",
                column: "GovernrateId");
        }
    }
}
