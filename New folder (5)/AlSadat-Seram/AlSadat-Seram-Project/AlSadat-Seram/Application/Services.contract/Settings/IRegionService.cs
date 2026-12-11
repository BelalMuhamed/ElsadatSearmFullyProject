using Application.DTOs.Authorization;
using Application.DTOs.Settings;
using Domain.Common;

namespace Application.Services.contract.Settings;

/// <summary>Governorates and their cities (screen 76, contract M2 §2.1).</summary>
public interface IRegionService
{
    /// <summary>Every governorate with its cities, inactive ones too, by name.</summary>
    Task<Result<IReadOnlyList<GovernorateDto>>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>New governorate → 201. 409 <c>Region.GovernorateNameTaken</c>.</summary>
    Task<Result<CreatedIdDto>> AddGovernorateAsync(ReferenceNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Renames a governorate.</summary>
    Task<Result<CreatedIdDto>> UpdateGovernorateAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Hides or shows a governorate's cities in new choices; each city keeps its own state.</summary>
    Task<Result<CreatedIdDto>> SetGovernorateActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Deletes a governorate without cities. 409 <c>Region.GovernorateHasCities</c>.</summary>
    Task<Result<CreatedIdDto>> DeleteGovernorateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>New city → 201. 409 <c>Region.CityNameTaken</c> in the same governorate.</summary>
    Task<Result<CreatedIdDto>> AddCityAsync(int governorateId, ReferenceNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Renames a city.</summary>
    Task<Result<CreatedIdDto>> UpdateCityAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Hides or shows a city in new choices.</summary>
    Task<Result<CreatedIdDto>> SetCityActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Deletes a city nothing uses. 409 <c>Region.CityInUse</c>.</summary>
    Task<Result<CreatedIdDto>> DeleteCityAsync(int id, CancellationToken cancellationToken = default);
}
