using System.Globalization;
using System.Net;
using Application.Common.Import;
using Application.DTOs.Files;
using Application.DTOs.Import;
using Application.Services.contract.Import;
using Application.Services.contract.LocalizationService;
using ClosedXML.Excel;
using Domain.Repositories.contract;
using Domain.UnitOfWork.Contract;
using Infrastructure.Services.ImportServices;
using Microsoft.EntityFrameworkCore.Storage;
using Xunit;

namespace Application.UnitTests.Import;

/// <summary>
/// Unit tests for the import engine (FE-S4, D60–D62) with a throwaway customers definition: real
/// .xlsx files built with ClosedXML, a fake unit of work, and Arabic texts.
/// </summary>
public class ImportServiceTests
{
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CustomersImport _definition = new();
    private readonly ImportService _service;

    public ImportServiceTests()
        => _service = new ImportService(new FakeLocalization(), _unitOfWork, TimeProvider.System);

    private static readonly object?[] Header = ["الاسم *", "الموبايل *", "الخصم الأول"];

    [Fact]
    public async Task Preview_reads_every_row_with_its_excel_row_number_and_errors()
    {
        var file = Xlsx(Header,
            ["محلات النجار", "01001234567", "٣"],
            ["مؤسسة الفتح", "0101234", "5"],
            [null, "01099887766", null],
            ["معرض الهدى", "01155443322", "150"]);

        var preview = (await _service.PreviewAsync(_definition, Upload(file, @"C:\Users\x\عملاء الغربية.xlsx"))).Data!;

        Assert.Equal("عملاء الغربية.xlsx", preview.FileName);
        Assert.Equal(["name", "phone", "discount"], preview.Columns.Select(c => c.Key));
        Assert.Equal("الموبايل", preview.Columns[1].Header);
        Assert.Equal([2, 3, 4, 5], preview.Rows.Select(r => r.Row));
        Assert.Equal((1, 3), (preview.ValidCount, preview.InvalidCount));
        Assert.Equal("٣", preview.Rows[0].Values["discount"]); // shown as typed; the definition reads it as 3
        Assert.Equal(new ImportCellErrorDto("phone", "الرقم لازم ١١ رقم"), Assert.Single(preview.Rows[1].Errors));
        Assert.Equal(new ImportCellErrorDto("name", "الاسم إجباري"), Assert.Single(preview.Rows[2].Errors));
        Assert.Equal(new ImportCellErrorDto("discount", "لازم بين 0 و100"), Assert.Single(preview.Rows[3].Errors));
    }

    [Fact]
    public async Task English_headers_a_title_above_and_unknown_columns_still_read()
    {
        var file = Xlsx(
            ["Customers of Gharbia"],
            [],
            ["Notes", "  first   DISCOUNT ", "Name*", "Mobile"],
            ["عميل قديم", "2", "محلات النجار", "01001234567"]);

        var preview = (await _service.PreviewAsync(_definition, Upload(file))).Data!;

        var row = Assert.Single(preview.Rows);
        Assert.Equal(4, row.Row);
        Assert.Equal("محلات النجار", row.Values["name"]);
        Assert.Equal("2", row.Values["discount"]);
        Assert.False(row.Values.ContainsKey("Notes"));
        Assert.Empty(row.Errors);
    }

    [Fact]
    public async Task Numbers_and_dates_typed_in_excel_come_back_as_plain_text()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("x");
        sheet.Cell(1, 1).Value = "الاسم";
        sheet.Cell(1, 2).Value = "الموبايل";
        sheet.Cell(1, 3).Value = "الخصم الأول";
        sheet.Cell(2, 1).Value = new DateTime(2026, 10, 18);
        sheet.Cell(2, 2).Value = 1001234567d; // a phone typed as a number loses its 0
        sheet.Cell(2, 3).FormulaA1 = "2+3";

        var row = Assert.Single((await _service.PreviewAsync(_definition, Upload(Save(workbook)))).Data!.Rows);

        Assert.Equal("2026-10-18", row.Values["name"]);
        Assert.Equal("1001234567", row.Values["phone"]);
        Assert.Equal("5", row.Values["discount"]);
    }

    [Fact]
    public async Task Missing_required_column_names_it()
    {
        var result = await _service.PreviewAsync(_definition, Upload(Xlsx(["الاسم", "الخصم الأول"], ["محلات النجار", "3"])));

        Assert.Equal((HttpStatusCode.BadRequest, ImportErrorCodes.MissingColumns), (result.StatusCode, result.Code));
        Assert.Equal(["الموبايل"], result.MessageArgs!);
    }

    [Fact]
    public async Task A_file_that_is_not_xlsx_is_refused()
    {
        var pdf = await _service.PreviewAsync(_definition, Upload("%PDF-1.7 not excel"u8.ToArray()));
        var zip = await _service.PreviewAsync(_definition, Upload([0x50, 0x4B, 0x03, 0x04, 1, 2, 3, 4]));

        Assert.Equal(ImportErrorCodes.NotExcel, pdf.Code);
        Assert.Equal(ImportErrorCodes.NotExcel, zip.Code);
    }

    [Fact]
    public async Task Empty_and_too_large_files_are_refused()
    {
        Assert.Equal(ImportService.FileEmptyKey, (await _service.PreviewAsync(_definition, Upload([]))).Code);
        var big = new byte[ImportLimits.MaxBytes + 1];
        Assert.Equal(ImportService.FileTooLargeKey, (await _service.PreviewAsync(_definition, Upload(big))).Code);
    }

    [Fact]
    public async Task A_header_without_rows_has_no_rows()
        => Assert.Equal(ImportErrorCodes.NoRows, (await _service.PreviewAsync(_definition, Upload(Xlsx(Header, [null, null, null])))).Code);

    [Fact]
    public async Task More_than_the_row_limit_is_refused()
    {
        var rows = Enumerable.Range(0, ImportLimits.MaxRows + 1)
            .Select(i => new object?[] { $"عميل {i}", (1000000000 + i).ToString("00000000000", CultureInfo.InvariantCulture), null })
            .ToArray();

        var result = await _service.PreviewAsync(_definition, Upload(Xlsx([Header, .. rows])));

        Assert.Equal(ImportErrorCodes.TooManyRows, result.Code);
    }

    [Fact]
    public async Task Batch_checks_mark_repeated_and_registered_phones()
    {
        var file = Xlsx(Header,
            ["محلات النجار", "01001234567", null],
            ["محلات أبو زيد الجديدة", "01011122233", null],
            ["النجار تاني", "01001234567", null]);

        var rows = (await _service.PreviewAsync(_definition, Upload(file))).Data!.Rows;

        Assert.Empty(rows[0].Errors);
        Assert.Equal("متسجل قبل كده", Assert.Single(rows[1].Errors).Message);
        Assert.Equal("متكرر في الملف (زي صف 2)", Assert.Single(rows[2].Errors).Message);
    }

    [Fact]
    public async Task Import_saves_the_valid_rows_in_one_transaction_and_skips_the_rest()
    {
        var file = Xlsx(Header,
            ["محلات النجار", "01001234567", "3"],
            ["مؤسسة الفتح", "0101234", null],
            ["معرض الهدى", "01155443322", null]);

        var result = (await _service.ImportAsync(_definition, Upload(file))).Data!;

        Assert.Equal(2, result.Added);
        Assert.Equal(3, Assert.Single(result.Skipped).Row);
        Assert.Equal(["محلات النجار", "معرض الهدى"], _definition.Saved.Select(c => c.Name));
        Assert.Equal(3, _definition.Saved[0].Discount);
        Assert.Equal((1, 1, 0), (_unitOfWork.Begun, _unitOfWork.Committed, _unitOfWork.RolledBack));
    }

    [Fact]
    public async Task Import_joins_the_callers_transaction()
    {
        _unitOfWork.Active = true;

        await _service.ImportAsync(_definition, Upload(Xlsx(Header, ["محلات النجار", "01001234567", null])));

        Assert.Equal((0, 0), (_unitOfWork.Begun, _unitOfWork.Committed));
        Assert.Single(_definition.Saved);
    }

    [Fact]
    public async Task A_failed_save_rolls_back_and_is_rethrown()
    {
        _definition.FailOnSave = true;

        await Assert.ThrowsAsync<InvalidOperationException>(()
            => _service.ImportAsync(_definition, Upload(Xlsx(Header, ["محلات النجار", "01001234567", null]))));

        Assert.Equal((1, 0, 1), (_unitOfWork.Begun, _unitOfWork.Committed, _unitOfWork.RolledBack));
    }

    [Fact]
    public async Task Import_with_no_valid_row_saves_nothing()
    {
        var result = await _service.ImportAsync(_definition, Upload(Xlsx(Header, ["مؤسسة الفتح", "0101234", null])));

        Assert.Equal(ImportErrorCodes.NothingValid, result.Code);
        Assert.Equal(0, _unitOfWork.Begun);
    }

    [Fact]
    public async Task Errors_file_has_the_bad_rows_and_their_reasons_and_reads_back()
    {
        var file = Xlsx(Header,
            ["محلات النجار", "01001234567", null],
            ["=HYPERLINK(\"x\")", "0101234", "150"]);

        var errors = (await _service.ErrorsFileAsync(_definition, Upload(file))).Data!;

        Assert.Matches(@"^customers-errors-\d{8}-\d{4}\.xlsx$", errors.FileName);
        using (var workbook = new XLWorkbook(new MemoryStream(errors.Content)))
        {
            var sheet = workbook.Worksheet(1);
            Assert.True(sheet.RightToLeft);
            Assert.Equal("الأخطاء", sheet.Cell(1, 4).GetText());
            Assert.Equal(2, sheet.LastRowUsed()!.RowNumber());
            Assert.False(sheet.Cell(2, 1).HasFormula);
            Assert.Equal("=HYPERLINK(\"x\")", sheet.Cell(2, 1).GetText());
            Assert.Equal("الموبايل: الرقم لازم ١١ رقم\nالخصم الأول: لازم بين 0 و100", sheet.Cell(2, 4).GetText());
        }

        // Fixed in Excel and uploaded again: the same headers match, «الأخطاء» is ignored.
        var again = (await _service.PreviewAsync(_definition, Upload(errors.Content))).Data!;
        Assert.Equal(2, Assert.Single(again.Rows).Row);
    }

    [Fact]
    public async Task Errors_file_for_a_clean_file_is_refused()
        => Assert.Equal(ImportErrorCodes.NoErrors,
            (await _service.ErrorsFileAsync(_definition, Upload(Xlsx(Header, ["محلات النجار", "01001234567", null])))).Code);

    [Fact]
    public async Task Template_has_marked_headers_and_text_columns()
    {
        var template = (await _service.TemplateAsync(_definition)).Data!;

        Assert.Equal("customers-template.xlsx", template.FileName);
        using (var workbook = new XLWorkbook(new MemoryStream(template.Content)))
        {
            var sheet = workbook.Worksheet(1);
            Assert.Equal("العملاء", sheet.Name);
            Assert.Equal(["الاسم *", "الموبايل *", "الخصم الأول"], Enumerable.Range(1, 3).Select(c => sheet.Cell(1, c).GetText()));
            Assert.Equal("@", sheet.Cell(2, 2).Style.NumberFormat.Format);
        }

        Assert.Equal(ImportErrorCodes.NoRows, (await _service.PreviewAsync(_definition, Upload(template.Content))).Code);
    }

    [Fact]
    public async Task Template_and_errors_file_offer_the_names_and_narrow_them_by_group()
    {
        _definition.Lists =
        [
            new("name", [new("الغربية"), new("المنوفية")]),
            new("discount", [new("زفتى", "الغربية"), new("طنطا", "الغربية"), new("منوف", "المنوفية")], "name")
        ];
        var template = (await _service.TemplateAsync(_definition)).Data!;
        var errors = (await _service.ErrorsFileAsync(_definition, Upload(Xlsx(Header, ["محلات النجار", "0100", null])))).Data!;

        foreach (var content in new[] { template.Content, errors.Content })
        {
            using var workbook = new XLWorkbook(new MemoryStream(content));
            Assert.Equal("العملاء", workbook.Worksheet(1).Name);
            Assert.Equal(XLWorksheetVisibility.Hidden, workbook.Worksheet("Lists").Visibility);
            var rules = workbook.Worksheet(1).DataValidations.ToDictionary(r => r.Ranges.Single().RangeAddress.ToString()!, r => r.MinValue);
            Assert.Equal("Lists!$B$1:$B$2", rules["A2:A5001"]);
            Assert.Equal(
                "IF(TRIM($A2)=\"\",Lists!$D$1:$D$3,OFFSET(Lists!$D$1,MATCH(TRIM($A2),Lists!$C$1:$C$3,0)-1,0,COUNTIF(Lists!$C$1:$C$3,TRIM($A2)),1))",
                rules["C2:C5001"]);
        }
    }

    [Fact]
    public async Task A_definition_that_drops_a_row_silently_is_a_bug()
    {
        _definition.DropSilently = true;

        await Assert.ThrowsAsync<InvalidOperationException>(()
            => _service.PreviewAsync(_definition, Upload(Xlsx(Header, ["محلات النجار", "01001234567", null]))));
    }

    private static AttachmentUpload Upload(byte[] content, string name = "customers.xlsx") => new(new MemoryStream(content), name);

    private static byte[] Xlsx(params object?[][] rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sheet1");
        for (var r = 0; r < rows.Length; r++)
        {
            for (var c = 0; c < rows[r].Length; c++)
            {
                if (rows[r][c] is string text)
                    sheet.Cell(r + 1, c + 1).SetValue(text);
            }
        }

        return Save(workbook);
    }

    private static byte[] Save(XLWorkbook workbook)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private sealed record Customer(string Name, string Phone, int Discount);

    /// <summary>A throwaway module import: name and phone required, phone 11 digits and not registered.</summary>
    private sealed class CustomersImport : IImportDefinition<Customer>
    {
        private const string Registered = "01011122233";

        public List<Customer> Saved { get; } = [];
        public bool FailOnSave { get; set; }
        public bool DropSilently { get; set; }
        public IReadOnlyList<ImportList> Lists { get; set; } = [];

        public Task<IReadOnlyList<ImportList>> ListsAsync(string language, CancellationToken cancellationToken) => Task.FromResult(Lists);

        public string FileNamePrefix => "customers";
        public string TitleKey => "T.Customers";

        public IReadOnlyList<ImportField> Fields { get; } =
        [
            new("name", "H.Name", Required: true),
            new("phone", "H.Phone", Required: true),
            new("discount", "H.Discount", Required: false),
        ];

        public Customer? Parse(ImportRowContext row)
        {
            if (DropSilently)
                return null;

            var name = row.Text("name", 100);
            var phone = row.Text("phone") is { } text ? ImportRowContext.LatinDigits(text) : null;
            if (phone is not null && phone.Length != 11)
                row.AddError("phone", "T.PhoneLength");
            var discount = row.Integer("discount", 0, 100) ?? 0;
            return row.IsValid ? new Customer(name!, phone!, discount) : null;
        }

        public Task CheckAsync(IReadOnlyList<ImportCandidate<Customer>> rows, CancellationToken cancellationToken)
        {
            ImportRows.MarkDuplicates(rows.Select(r => r.Context), "phone");
            foreach (var row in rows.Where(r => r.Value.Phone == Registered))
                row.Context.AddError("phone", "T.PhoneTaken");
            return Task.CompletedTask;
        }

        public Task SaveAsync(IReadOnlyList<Customer> rows, CancellationToken cancellationToken)
        {
            if (FailOnSave)
                throw new InvalidOperationException("database down");
            Saved.AddRange(rows);
            return Task.CompletedTask;
        }
    }

    /// <summary>Arabic requests; the header keys also have English texts, like LocalizationResources.</summary>
    private sealed class FakeLocalization : ILocalizationService
    {
        private static readonly Dictionary<string, (string Ar, string En)> Texts = new()
        {
            ["T.Customers"] = ("العملاء", "Customers"),
            ["H.Name"] = ("الاسم", "Name"),
            ["H.Phone"] = ("الموبايل", "Mobile"),
            ["H.Discount"] = ("الخصم الأول", "First discount"),
            ["T.PhoneLength"] = ("الرقم لازم ١١ رقم", "11 digits"),
            ["T.PhoneTaken"] = ("متسجل قبل كده", "Already registered"),
            [ImportErrorCodes.Required] = ("{0} إجباري", "{0} is required"),
            [ImportErrorCodes.OutOfRange] = ("لازم بين {0} و{1}", "Must be between {0} and {1}"),
            [ImportErrorCodes.DuplicateInFile] = ("متكرر في الملف (زي صف {0})", "Repeated (row {0})"),
            [ImportErrorCodes.ErrorsHeader] = ("الأخطاء", "Errors"),
        };

        public string CurrentLanguage => "ar";

        public string Resolve(string keyOrLiteral, params object[] args)
            => Texts.TryGetValue(keyOrLiteral, out var text) ? string.Format(CultureInfo.InvariantCulture, text.Ar, args) : keyOrLiteral;

        public IReadOnlyList<string> AllTexts(string keyOrLiteral)
            => Texts.TryGetValue(keyOrLiteral, out var text) ? [text.Ar, text.En] : [keyOrLiteral];
    }

    /// <summary>Counts the transaction calls.</summary>
    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public bool Active { get; set; }
        public int Begun { get; private set; }
        public int Committed { get; private set; }
        public int RolledBack { get; private set; }

        public Task BeginTransactionAsync()
        {
            Begun++;
            return Task.CompletedTask;
        }

        public Task CommitAsync()
        {
            Committed++;
            return Task.CompletedTask;
        }

        public Task RollbackAsync()
        {
            RolledBack++;
            return Task.CompletedTask;
        }

        public bool IsTransactionActive() => Active;

        public IGenericRepository<T, TKey> GetRepository<T, TKey>() where T : class where TKey : IEquatable<TKey> => throw new NotSupportedException();
        public Task<int> SaveChangesAsync() => throw new NotSupportedException();
        public Task<IDbContextTransaction> BeginTransactionAsyncM() => throw new NotSupportedException();
        public Task LogError(Exception ex) => throw new NotSupportedException();
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
