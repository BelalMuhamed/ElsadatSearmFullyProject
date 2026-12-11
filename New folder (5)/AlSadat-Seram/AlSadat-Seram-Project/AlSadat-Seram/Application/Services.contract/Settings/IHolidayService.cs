using Application.DTOs.Authorization;
using Application.DTOs.Settings;
using Domain.Common;

namespace Application.Services.contract.Settings;

/// <summary>Public holidays (screen 77, contract M2 §2.3).</summary>
public interface IHolidayService
{
    /// <summary>The holidays with a day in <paramref name="year"/>; null = this year on the company's clock.</summary>
    Task<Result<HolidayYearDto>> ListAsync(int? year, CancellationToken cancellationToken = default);

    /// <summary>New holiday → 201. 400 <c>Holiday.InvalidRange</c> / <c>Holiday.TooLong</c>, 409 <c>Holiday.Duplicate</c>.</summary>
    Task<Result<CreatedIdDto>> AddAsync(HolidayRequest request, CancellationToken cancellationToken = default);

    /// <summary>Edits a holiday, a past one too until M9 (D102).</summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, HolidayRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a holiday.</summary>
    Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
