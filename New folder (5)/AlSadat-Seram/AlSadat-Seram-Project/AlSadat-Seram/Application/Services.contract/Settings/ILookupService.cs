using Application.DTOs.Settings;
using Domain.Common;

namespace Application.Services.contract.Settings;

/// <summary>
/// The choices other modules' forms offer (contract M2 §2.5): active records only, by name, plus the
/// one a form already holds, so editing an old record doesn't show an empty field.
/// </summary>
public interface ILookupService
{
    /// <summary>Governorates and their cities.</summary>
    /// <param name="includeCityId">The city the form holds.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<IReadOnlyList<RegionLookupDto>>> RegionsAsync(int? includeCityId, CancellationToken cancellationToken = default);

    /// <summary>Leave types.</summary>
    /// <param name="includeId">The one the form holds.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<IReadOnlyList<LeaveTypeLookupDto>>> LeaveTypesAsync(int? includeId, CancellationToken cancellationToken = default);

    /// <summary>Departments.</summary>
    /// <param name="includeId">The one the form holds.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<IReadOnlyList<LookupDto>>> DepartmentsAsync(int? includeId, CancellationToken cancellationToken = default);

    /// <summary>The general discounts; zeros before they are set.</summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<GeneralDiscountsDto>> GeneralDiscountsAsync(CancellationToken cancellationToken = default);

    /// <summary>The company's VAT rate, for whoever writes invoices without seeing the company's details.</summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<VatRateDto>> VatRateAsync(CancellationToken cancellationToken = default);
}
