using Application.DTOs.Users;
using Domain.Common;

namespace Application.Services.contract.Users;

/// <summary>The signed-in user's own account and settings (screen 7, contract M1 §2.2).</summary>
public interface IMeService
{
    /// <summary>My settings, or the defaults when I never saved any.</summary>
    Task<Result<MyPreferencesDto>> GetPreferencesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the fields sent and keeps the rest. 400 <c>Common.ValidationFailed</c> for an unknown
    /// document type or paper in <c>lastPaperByDocument</c>, or a <c>dashboardLayout</c> that is not a
    /// JSON object/array or is too long.
    /// </summary>
    Task<Result<MyPreferencesDto>> UpdatePreferencesAsync(UpdateMyPreferencesRequest request, CancellationToken cancellationToken = default);
}
