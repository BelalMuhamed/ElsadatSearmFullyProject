using Application.Common;
using Application.DTOs.FinanceDtos.Posting;
using Application.DTOs.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Purchases;

/// <summary>Shows an entry before it is posted, with its account names; for confirming an invoice and a return.</summary>
internal static class PurchaseEntryPreview
{
    public static async Task<PurchaseEntryPreviewDto> OfAsync(
        AppDbContext context, List<JournalDraftLine> lines, string language, CancellationToken cancellationToken)
    {
        var codes = lines.Select(l => l.SystemAccount).OfType<SystemAccountCode>().Distinct().ToList();
        var ids = lines.Select(l => l.AccountId).OfType<int>().Distinct().ToList();
        var accounts = await context.Accounts
            .AsNoTracking()
            .Where(a => ids.Contains(a.Id) || (a.SystemCode != null && codes.Contains(a.SystemCode.Value)))
            .Select(a => new { a.Id, a.SystemCode, a.NameAr, a.NameEn })
            .ToListAsync(cancellationToken);
        return new PurchaseEntryPreviewDto(
            lines.ConvertAll(l =>
            {
                var account = accounts.Single(a => l.SystemAccount is { } code ? a.SystemCode == code : a.Id == l.AccountId);
                return new PurchaseEntryLineDto(LocalizedNames.Pick(account.NameAr, account.NameEn, language),
                    l.Description, l.Debit > 0 ? l.Debit : null, l.Credit > 0 ? l.Credit : null);
            }),
            lines.Sum(l => l.Debit),
            lines.Sum(l => l.Credit));
    }
}
