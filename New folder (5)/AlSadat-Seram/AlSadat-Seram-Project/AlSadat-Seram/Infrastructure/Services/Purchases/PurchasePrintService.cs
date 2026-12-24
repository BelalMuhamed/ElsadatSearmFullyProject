using Application.DTOs.Files;
using Application.DTOs.Purchases;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Purchases;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Printing;
using System.Globalization;

namespace Infrastructure.Services.Purchases;

/// <inheritdoc cref="IPurchasePrintService" />
public sealed class PurchasePrintService(
    IPurchaseInvoiceDetailsService invoices,
    IPurchaseReturnReadService returns,
    IDocumentPrinter printer,
    ILocalizationService localization) : IPurchasePrintService
{
    private const string DayFormat = "dd / MM / yyyy";
    private const string TimeFormat = "dd / MM / yyyy HH:mm";

    /// <inheritdoc />
    public async Task<Result<FileDownload>> InvoiceAsync(int id, CancellationToken cancellationToken = default)
    {
        var found = await invoices.GetAsync(id, cancellationToken);
        if (!found.IsSuccess)
            return Result<FileDownload>.FailureFrom(found);

        // The endpoint needs the prices policy, the same codes the details read their amounts by (D174).
        var invoice = found.Data!;
        return await PrintAsync(PrintTemplate.PurchaseInvoice, DocumentType.PurchaseInvoice, id, invoice.Number, print =>
        {
            var fields = new List<PaperField>
            {
                new(Label("Supplier"), invoice.Supplier.Name),
                new(Label("Phone"), print.Ltr(invoice.Supplier.Phone)),
                new(Label("Date"), Day(print, invoice.Date))
            };
            if (invoice.SupplierInvoiceNumber is { } paperNumber)
                fields.Add(new PaperField(Label("SupplierNumber"), print.Ltr(paperNumber)));
            if (invoice.DiscountAmount == 0)
                return Priced(fields, invoice.Lines, [new PaperTotal(Label("Net"), invoice.NetAmount!.Value)]);
            return Priced(fields, invoice.Lines,
            [
                new PaperTotal(Label("LinesTotal"), invoice.LinesTotal!.Value),
                new PaperTotal(Label("Discount"), invoice.DiscountAmount!.Value),
                new PaperTotal(Label("Net"), invoice.NetAmount!.Value)
            ]);

            PricedPurchaseDocument Priced(List<PaperField> head, IReadOnlyList<PurchaseInvoiceLineDto> lines, List<PaperTotal> totals)
            {
                totals.Add(new PaperTotal(VatLabel(print, invoice.VatRate), invoice.VatAmount!.Value));
                totals.Add(new PaperTotal(Label("Total"), invoice.TotalAmount!.Value, IsMain: true));
                return new PricedPurchaseDocument(print, new PricedPaper(
                    Mark(invoice.Status, "Purchases"), head,
                    new PricedPaperLabels(Label("Code"), Label("Product"), Label("Quantity"), Label("UnitPrice"), Label("LineDiscount"), Label("Amount")),
                    lines.Select(l => new PricedPaperLine(l.ProductCode, l.ProductName, l.Quantity, l.UnitPrice!.Value, l.DiscountAmount, l.LineTotal!.Value)).ToList(),
                    totals,
                    string.IsNullOrWhiteSpace(invoice.Note) ? [] : [new PaperField(Label("Note"), invoice.Note)]));
            }
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ReceiptAsync(int id, int warehouseId, CancellationToken cancellationToken = default)
    {
        var found = await invoices.ReceiptAsync(id, warehouseId, cancellationToken);
        if (!found.IsSuccess)
            return Result<FileDownload>.FailureFrom(found);

        var slip = found.Data!;
        return await PrintAsync(PrintTemplate.PurchaseReceipt, DocumentType.PurchaseInvoice, id, slip.Number, print =>
        {
            var fields = new List<PaperField>
            {
                new(Label("Warehouse"), slip.WarehouseName),
                new(Label("Supplier"), slip.SupplierName),
                new(Label("Date"), Time(print, slip.ConfirmedAt)),
                new(Label("ConfirmedBy"), slip.ConfirmedBy ?? string.Empty)
            };
            if (slip.SupplierInvoiceNumber is { } paperNumber)
                fields.Add(new PaperField(Label("SupplierNumber"), print.Ltr(paperNumber)));
            return Slip(print, slip.IsCancelled ? Mark(nameof(PurchaseInvoiceStatus.Cancelled), "Purchases") : null, fields, slip.Lines);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ReturnAsync(int id, CancellationToken cancellationToken = default)
    {
        var found = await returns.GetAsync(id, cancellationToken);
        if (!found.IsSuccess)
            return Result<FileDownload>.FailureFrom(found);

        // Like the invoice: the endpoint needs the prices policy (D174).
        var item = found.Data!;
        return await PrintAsync(PrintTemplate.PurchaseReturn, DocumentType.PurchaseReturn, id, item.Number, print =>
            new PricedPurchaseDocument(print, new PricedPaper(
                Mark(item.Status, "PurchaseReturns"),
                [
                    new PaperField(Label("Supplier"), item.Supplier.Name),
                    new PaperField(Label("Phone"), print.Ltr(item.Supplier.Phone)),
                    new PaperField(Label("Date"), Day(print, item.Date)),
                    new PaperField(Label("Invoice"), print.Ltr(item.InvoiceNumber))
                ],
                new PricedPaperLabels(Label("Code"), Label("Product"), Label("Quantity"), Label("NetPrice"), null, Label("Amount")),
                item.Lines.Select(l => new PricedPaperLine(l.ProductCode, l.ProductName, l.Quantity, l.UnitPrice!.Value, null, l.NetAmount!.Value)).ToList(),
                [
                    new PaperTotal(Label("Net"), item.NetAmount!.Value),
                    new PaperTotal(Label("Vat"), item.VatAmount!.Value),
                    new PaperTotal(Label("Total"), item.TotalAmount!.Value, IsMain: true)
                ],
                [new PaperField(Label("Reason"), item.Reason)])), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ReturnSlipAsync(int id, int warehouseId, CancellationToken cancellationToken = default)
    {
        var found = await returns.SlipAsync(id, warehouseId, cancellationToken);
        if (!found.IsSuccess)
            return Result<FileDownload>.FailureFrom(found);

        var slip = found.Data!;
        return await PrintAsync(PrintTemplate.PurchaseReturnSlip, DocumentType.PurchaseReturn, id, slip.Number, print =>
            Slip(print, slip.IsCancelled ? Mark(nameof(PurchaseReturnStatus.Cancelled), "PurchaseReturns") : null,
            [
                new PaperField(Label("Warehouse"), slip.WarehouseName),
                new PaperField(Label("Supplier"), slip.SupplierName),
                new PaperField(Label("Date"), Time(print, slip.ConfirmedAt)),
                new PaperField(Label("ConfirmedBy"), slip.ConfirmedBy ?? string.Empty),
                new PaperField(Label("Invoice"), print.Ltr(slip.InvoiceNumber)),
                new PaperField(Label("Reason"), slip.Reason)
            ], slip.Lines), cancellationToken);
    }

    private async Task<Result<FileDownload>> PrintAsync(
        PrintTemplate template, DocumentType type, int id, string? number, Func<PrintContext, PrintDocumentBase> compose, CancellationToken cancellationToken)
        // A draft has no number yet (D164), and the file needs a name.
        => Result<FileDownload>.Success(await printer.PrintAsync(
            new PrintJob(template, type, id, number ?? string.Create(CultureInfo.InvariantCulture, $"DRAFT-{id}"), PaperSize.A4), compose, cancellationToken));

    private WarehouseSlipDocument Slip(PrintContext print, string? mark, IReadOnlyList<PaperField> fields, IReadOnlyList<PurchaseReceiptSlipLineDto> lines)
        => new(print, new SlipPaper(
            mark, fields, Label("Code"), Label("Product"), Label("Quantity"), Label("TotalQuantity"),
            lines.Select(l => new SlipPaperLine(l.ProductCode, l.ProductName, l.Quantity)).ToList(),
            (Label("DeliveredBy"), Label("ReceivedBy"))));

    /// <summary>The status word for anything that isn't in force.</summary>
    private string? Mark(string status, string texts)
        => status == nameof(PurchaseInvoiceStatus.Confirmed) ? null : localization.Resolve($"{texts}.Status.{status}");

    private string VatLabel(PrintContext print, decimal rate)
        => localization.Resolve("Purchases.Print.VatRate", print.Digits(rate.ToString("0.##", CultureInfo.InvariantCulture)));

    private string Label(string name) => localization.Resolve($"Purchases.Print.{name}");

    private static string Day(PrintContext print, DateOnly day) => print.Digits(day.ToString(DayFormat, CultureInfo.InvariantCulture));

    private static string Time(PrintContext print, DateTime utc)
        => print.Digits(CompanyClock.ToLocal(utc).ToString(TimeFormat, CultureInfo.InvariantCulture));
}
