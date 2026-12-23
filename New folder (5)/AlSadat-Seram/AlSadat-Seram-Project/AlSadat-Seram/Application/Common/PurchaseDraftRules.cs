using Application.DTOs.Purchases;
using Domain.Entities.Purchases;
using Domain.Entities.Settings;
using Domain.Enums;

namespace Application.Common;

/// <summary>What a purchase draft must satisfy before the database is asked (contract M6 §1.3, §1.4). Pure.</summary>
public static class PurchaseDraftRules
{
    public const string NoLines = "Purchase.NoLines";
    public const string TooManyLines = "Purchase.TooManyLines";
    public const string DiscountTooBig = "Purchase.DiscountTooBig";
    public const string FutureDate = "Purchase.FutureDate";
    public const string InvalidQuantity = "Purchase.InvalidQuantity";
    public const string InvalidMoney = "Purchase.InvalidMoney";
    public const string TotalTooBig = "Purchase.TotalTooBig";
    private const string Required = "Common.Required";

    /// <summary>The wrong fields with their message keys, or null when the draft can be computed.</summary>
    /// <param name="request">The draft; it has at least one line.</param>
    /// <param name="today">The company's day.</param>
    public static Dictionary<string, string[]>? Errors(SavePurchaseInvoiceRequest request, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new Dictionary<string, string[]>();
        if (request.SupplierInvoiceDate > today)
            errors["supplierInvoiceDate"] = [FutureDate];
        if (request.VatRate is not { } vatRate || !CompanyProfile.IsValidVatRate(vatRate))
            errors["vatRate"] = ["Company.InvalidVatRate"];

        for (var i = 0; i < request.Lines.Count; i++)
        {
            var line = request.Lines[i];
            var quantityOk = Quantities.IsValidLine(line.Quantity);
            var priceOk = line.UnitPrice is <= PurchaseTotals.MaxUnitPrice && IsMoney(line.UnitPrice.Value);
            if (!quantityOk)
                errors[$"lines[{i}].quantity"] = [InvalidQuantity];
            if (!priceOk)
                errors[$"lines[{i}].unitPrice"] = [InvalidMoney];

            var error = DiscountShapeError(line.DiscountType, line.DiscountValue);
            if (error is null && quantityOk && priceOk
                && PurchaseTotals.IsDiscountTooBig(PurchaseTotals.Gross(Input(line)), line.DiscountType, line.DiscountValue))
                error = DiscountTooBig;
            if (error is not null)
                errors[$"lines[{i}].discountValue"] = [error];
        }

        if (DiscountShapeError(request.DiscountType, request.DiscountValue) is { } shape)
            errors["discountValue"] = [shape];
        if (errors.Count > 0)
            return errors;

        // The invoice discount is taken from the lines, so it is checked only once they are right.
        var linesTotal = PurchaseTotals.SumOfLines(Inputs(request));
        if (linesTotal > PurchaseTotals.MaxLinesTotal)
            errors["lines"] = [TotalTooBig];
        else if (PurchaseTotals.IsDiscountTooBig(linesTotal, request.DiscountType, request.DiscountValue))
            errors["discountValue"] = [DiscountTooBig];
        return errors.Count > 0 ? errors : null;
    }

    /// <summary>The lines as the calculator reads them; call it only when <see cref="Errors"/> found nothing.</summary>
    public static List<PurchaseLineInput> Inputs(SavePurchaseInvoiceRequest request) => request.Lines.ConvertAll(Input);

    private static PurchaseLineInput Input(PurchaseLineRequest line)
        => new(line.Quantity!.Value, line.UnitPrice!.Value, line.DiscountType, line.DiscountValue);

    /// <summary>A type and a value come together.</summary>
    private static string? DiscountShapeError(DiscountType? type, decimal? value)
    {
        if (type is null && value is null)
            return null;
        if (type is null || value is null)
            return Required;
        return IsMoney(value.Value) ? null : InvalidMoney;
    }

    private static bool IsMoney(decimal value)
        => value >= 0m && decimal.Round(value, PurchaseTotals.MoneyDecimals) == value;
}
