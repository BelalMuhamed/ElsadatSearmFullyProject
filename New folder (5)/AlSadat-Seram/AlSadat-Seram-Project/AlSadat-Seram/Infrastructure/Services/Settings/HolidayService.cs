using Application.Common;
using Application.DTOs.Authorization;
using Application.DTOs.Settings;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Domain.Entities.HR;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Settings;

/// <inheritdoc cref="IHolidayService" />
public sealed class HolidayService(
    AppDbContext context,
    ILocalizationService localization,
    TimeProvider timeProvider) : IHolidayService
{
    private const string NotFound = "Holiday.NotFound";
    private const string Duplicate = "Holiday.Duplicate";
    private const string InvalidRange = "Holiday.InvalidRange";
    private const string TooLong = "Holiday.TooLong";
    private const string Saved = "Holiday.Saved";
    private const string ToDateField = "toDate";

    /// <inheritdoc />
    public async Task<Result<HolidayYearDto>> ListAsync(int? year, CancellationToken cancellationToken = default)
    {
        var shown = year ?? CompanyClock.Now(timeProvider).Year;
        var firstDay = new DateOnly(shown, 1, 1);
        var rows = await context.PublicHoliday
            .AsNoTracking()
            .Where(PublicHoliday.Touches(firstDay, firstDay.AddYears(1).AddDays(-1)))
            .OrderBy(h => h.FromDate)
            .ThenBy(h => h.Id)
            .Select(h => new { h.Id, h.NameAr, h.NameEn, h.FromDate, h.ToDate })
            .ToListAsync(cancellationToken);

        var language = localization.CurrentLanguage;
        var items = rows
            .Select(h => new HolidayDto(h.Id, LocalizedNames.Pick(h.NameAr, h.NameEn, language), h.NameAr, h.NameEn,
                h.FromDate, h.ToDate, DaysIn(h.FromDate, h.ToDate)))
            .ToList();
        return Result<HolidayYearDto>.Success(new HolidayYearDto(shown, items), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(HolidayRequest request, CancellationToken cancellationToken = default)
    {
        var holiday = new PublicHoliday();
        if (await FillAsync(holiday, request, cancellationToken) is { } failure)
            return failure;

        context.PublicHoliday.Add(holiday);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(holiday.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, HolidayRequest request, CancellationToken cancellationToken = default)
    {
        var holiday = await context.PublicHoliday.FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
        if (holiday is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (await FillAsync(holiday, request, cancellationToken) is { } failure)
            return failure;

        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var holiday = await context.PublicHoliday.FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
        if (holiday is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        context.PublicHoliday.Remove(holiday);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey("Holiday.Deleted", new CreatedIdDto(id));
    }

    /// <summary>Puts the form on the holiday, or says why it can't be saved.</summary>
    private async Task<Result<CreatedIdDto>?> FillAsync(PublicHoliday holiday, HolidayRequest request, CancellationToken cancellationToken)
    {
        // Required by the request's validation.
        var from = request.FromDate!.Value;
        var to = request.ToDate ?? from;
        if (to < from)
            return RangeFailure(InvalidRange);
        if (DaysIn(from, to) > PublicHoliday.MaxDays)
            return RangeFailure(TooLong);

        var name = request.NameAr.Trim();
        if (await context.PublicHoliday.AnyAsync(h => h.NameAr == name && h.FromDate == from && h.Id != holiday.Id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(Duplicate, HttpStatusCode.Conflict);

        LocalizedNames.Apply(holiday, request.NameAr, request.NameEn);
        holiday.FromDate = from;
        holiday.ToDate = to;
        return null;
    }

    private static Result<CreatedIdDto> RangeFailure(string key)
        => Result<CreatedIdDto>.ValidationFailure(new Dictionary<string, string[]> { [ToDateField] = [key] }, key);

    private static int DaysIn(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber + 1;
}
