using System.Globalization;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Printing;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Printing;

/// <summary>Builds the <see cref="PrintContext"/> of one print or PDF export (F12).</summary>
public interface IPrintContextFactory
{
    /// <summary>
    /// Reads the company data, the current user's name and the clock, and resolves the labels in
    /// the request's language. Throws <see cref="InvalidOperationException"/> when the request is anonymous.
    /// </summary>
    /// <param name="title">The form's title, already in the request's language.</param>
    /// <param name="documentNumber">The document number from the database; null for a report.</param>
    /// <param name="paperSize">A4 or A5.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    Task<PrintContext> CreateAsync(string title, string? documentNumber, PaperSize paperSize,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class PrintContextFactory(
    ICompanyProfileProvider companyProfile,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    AppDbContext context,
    TimeProvider timeProvider) : IPrintContextFactory
{
    /// <summary>The company's local time, used for «طبعها … · التاريخ».</summary>
    private const string CompanyTimeZoneId = "Egypt Standard Time";
    private const string PrintedAtFormat = "dd / MM / yyyy HH:mm";

    private static readonly TimeZoneInfo CompanyTimeZone = TimeZoneInfo.FindSystemTimeZoneById(CompanyTimeZoneId);

    /// <inheritdoc />
    public async Task<PrintContext> CreateAsync(string title, string? documentNumber, PaperSize paperSize,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var company = await companyProfile.GetAsync(cancellationToken);
        var userName = await context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken);

        var language = localization.CurrentLanguage;
        var printedAt = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), CompanyTimeZone)
            .ToString(PrintedAtFormat, CultureInfo.InvariantCulture);
        var printer = string.IsNullOrWhiteSpace(userName) ? localization.Resolve("Notification.Someone") : userName;

        var draft = new PrintContext(company, paperSize, title, documentNumber, language,
            PrintedByLine: string.Empty,
            PageLabelFormat: localization.Resolve("Print.PageOf"),
            CommercialRegisterLabel: localization.Resolve("Print.CommercialRegister"),
            TaxCardLabel: localization.Resolve("Print.TaxCard"));

        return draft with { PrintedByLine = localization.Resolve("Print.PrintedBy", printer, draft.Digits(printedAt)) };
    }
}
