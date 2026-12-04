using Application.DTOs.Users;
using Domain.Common;

namespace Application.Services.contract.Users;

/// <summary>The signed-in user's own account and settings (screen 7, contract M1 §2.2).</summary>
public interface IMeService
{
    /// <summary>My account as screen 7 shows it.</summary>
    Task<Result<MyProfileDto>> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves my username, phone and email. A new username or phone (what I sign in with) ends every
    /// session, mine included: <c>{ signedOut: true }</c>. 409 <c>User.UserNameTaken</c> /
    /// <c>User.PhoneTaken</c> / <c>User.EmailTaken</c>.
    /// </summary>
    Task<Result<UpdateMyProfileResultDto>> UpdateAsync(UpdateMyProfileRequest request, CancellationToken cancellationToken = default);

    /// <summary>My settings, or the defaults when I never saved any.</summary>
    Task<Result<MyPreferencesDto>> GetPreferencesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the fields sent and keeps the rest. 400 <c>Common.ValidationFailed</c> for an unknown
    /// document type or paper in <c>lastPaperByDocument</c>, or a <c>dashboardLayout</c> that is not a
    /// JSON object/array or is too long.
    /// </summary>
    Task<Result<MyPreferencesDto>> UpdatePreferencesAsync(UpdateMyPreferencesRequest request, CancellationToken cancellationToken = default);
}
