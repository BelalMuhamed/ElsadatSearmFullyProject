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
    /// <param name="byLineKey">
    /// The footer's message key with {0} = name and {1} = time: <see cref="PrintContextFactory.PrintedByKey"/>
    /// for prints, <see cref="PrintContextFactory.ExportedByKey"/> for exports.
    /// </param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    Task<PrintContext> CreateAsync(string title, string? documentNumber, PaperSize paperSize,
        string byLineKey = PrintContextFactory.PrintedByKey, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class PrintContextFactory(
    ICompanyProfileProvider companyProfile,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    AppDbContext context,
    TimeProvider timeProvider) : IPrintContextFactory
{
    /// <summary>«طبعها {0} · {1}».</summary>
    public const string PrintedByKey = "Print.PrintedBy";

    /// <summary>«صدّره {0} · {1}».</summary>
    public const string ExportedByKey = "Export.ExportedBy";

    /// <summary>The date and time in the footer, in company-local time.</summary>
    private const string PrintedAtFormat = "dd / MM / yyyy HH:mm";

    /// <inheritdoc />
    public async Task<PrintContext> CreateAsync(string title, string? documentNumber, PaperSize paperSize,
        string byLineKey = PrintedByKey, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var company = await companyProfile.GetAsync(cancellationToken);
        var userName = await context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken);

        var language = localization.CurrentLanguage;
        var printedAt = CompanyClock.Now(timeProvider).ToString(PrintedAtFormat, CultureInfo.InvariantCulture);
        var printer = string.IsNullOrWhiteSpace(userName) ? localization.Resolve("Notification.Someone") : userName;

        var draft = new PrintContext(company, paperSize, title, documentNumber, language,
            PrintedByLine: string.Empty,
            PageLabelFormat: localization.Resolve("Print.PageOf"),
            CommercialRegisterLabel: localization.Resolve("Print.CommercialRegister"),
            TaxCardLabel: localization.Resolve("Print.TaxCard"));

        return draft with { PrintedByLine = localization.Resolve(byLineKey, printer, draft.Digits(printedAt)) };
    }
}
