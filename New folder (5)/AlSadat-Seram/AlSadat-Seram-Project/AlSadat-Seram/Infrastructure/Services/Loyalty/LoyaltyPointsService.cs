using Application.CommonPagination;
using Application.DTOs.Loyalty;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Loyalty;
using Domain.Common;
using Domain.Entities.Loyalty;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Linq.Expressions;
using System.Net;

namespace Infrastructure.Services.Loyalty;

/// <inheritdoc cref="ILoyaltyPointsService" />
public sealed class LoyaltyPointsService(AppDbContext context, ILocalizationService localization, TimeProvider clock) : ILoyaltyPointsService
{
    /// <inheritdoc />
    public Task<Result<LoyaltyPointsDto>> ForCustomerAsync(int customerId, LoyaltyPointsQuery query, CancellationToken cancellationToken = default)
        => GetAsync(w => w.CustomerId == customerId, "Customer.NotFound", query, cancellationToken);

    /// <inheritdoc />
    public Task<Result<LoyaltyPointsDto>> ForPlumberAsync(int plumberId, LoyaltyPointsQuery query, CancellationToken cancellationToken = default)
        => GetAsync(w => w.PlumberId == plumberId, "Plumber.NotFound", query, cancellationToken);

    private async Task<Result<LoyaltyPointsDto>> GetAsync(
        Expression<Func<LoyaltyWallet, bool>> owner, string notFoundKey, LoyaltyPointsQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(CompanyClock.Now(clock));
        var from = query.From ?? new DateOnly(today.Year, today.Month, 1);
        var to = query.To ?? today;
        if (to < from)
            return Result<LoyaltyPointsDto>.FailureKey(ErrorCodes.InvalidDateRange);

        var wallet = await context.LoyaltyWallets
            .AsNoTracking()
            .Where(owner)
            .Select(w => new { w.Id, w.Points })
            .FirstOrDefaultAsync(cancellationToken);
        if (wallet is null)
            return Result<LoyaltyPointsDto>.FailureKey(notFoundKey, HttpStatusCode.NotFound);

        var start = CompanyClock.StartOfDayUtc(from);
        // The last representable day has no next one.
        var end = to == DateOnly.MaxValue ? DateTime.MaxValue : CompanyClock.StartOfDayUtc(to.AddDays(1));
        var walletEntries = context.LoyaltyLedgerEntries.AsNoTracking().Where(e => e.WalletId == wallet.Id);

        var fromInvoices = await walletEntries
            .Where(e => e.Status == LoyaltyEntryStatus.Posted && e.SettledAt >= start && e.SettledAt < end
                && (e.Reason == LoyaltyReason.InvoiceConfirmed || e.Reason == LoyaltyReason.InvoiceCancelled))
            .SumAsync(e => e.Points, cancellationToken);

        // A pending entry still needs an answer, so it shows whatever the period.
        var entries = walletEntries.Where(e => e.Status == LoyaltyEntryStatus.Pending || (e.SettledAt >= start && e.SettledAt < end));
        if (query.Reason is { } reason)
            entries = entries.Where(e => e.Reason == reason);

        var page = await entries
            .OrderBy(e => e.Status == LoyaltyEntryStatus.Pending ? 0 : 1)
            .ThenByDescending(e => e.SettledAt)
            .ThenByDescending(e => e.Id)
            .Select(e => new
            {
                e.Id,
                Date = e.SettledAt ?? e.CreatedAt,
                e.Reason,
                e.SourceType,
                e.SourceId,
                e.SourceNumber,
                CounterpartName = e.CounterpartWallet == null
                    ? null
                    : e.CounterpartWallet.Customer != null ? e.CounterpartWallet.Customer.User.FullName : e.CounterpartWallet.Plumber!.Name,
                e.Note,
                e.Points,
                e.Status,
                e.BalanceAfter
            })
            .ToPagedResultAsync(query, cancellationToken);

        var items = page.Items.Select(e => new LoyaltyPointsEntryDto(
            e.Id,
            DateTime.SpecifyKind(e.Date, DateTimeKind.Utc),
            e.Reason,
            localization.Resolve($"LoyaltyReason.{e.Reason}"),
            e.SourceNumber,
            e.SourceType is { } type && e.SourceId is { } id
                ? new LoyaltyLinkDto(type.ToString(), id.ToString(CultureInfo.InvariantCulture))
                : null,
            e.CounterpartName,
            e.Note,
            e.Points,
            e.Status,
            e.BalanceAfter)).ToList();
        return Result<LoyaltyPointsDto>.Success(new LoyaltyPointsDto(
            wallet.Points, fromInvoices, new PagedResult<LoyaltyPointsEntryDto>(items, page.TotalCount, page.Page, page.PageSize)), HttpStatusCode.OK);
    }
}
