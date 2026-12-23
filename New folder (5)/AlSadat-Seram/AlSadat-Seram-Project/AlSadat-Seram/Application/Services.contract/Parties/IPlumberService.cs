using Application.CommonPagination;
using Application.DTOs.Authorization;
using Application.DTOs.Files;
using Application.DTOs.Parties;
using Domain.Common;

namespace Application.Services.contract.Parties;

/// <summary>
/// Plumbers, screen 46's basic part and their list (contract M5 §2.3). A plumber has points and no money, so
/// there is no balance permission; a login is optional.
/// </summary>
public interface IPlumberService
{
    /// <summary>One page of plumbers, by name.</summary>
    Task<Result<PagedResult<PlumberListItemDto>>> ListAsync(PlumberListQuery query, CancellationToken cancellationToken = default);

    /// <summary>One plumber's file.</summary>
    Task<Result<PlumberDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// A new plumber with their wallet and no login → 201. 400 <c>Party.InvalidPhone</c>; 409
    /// <c>Plumber.PhoneTaken</c> / <c>Plumber.LicenseTaken</c>.
    /// </summary>
    Task<Result<CreatedIdDto>> AddAsync(SavePlumberRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Edits a plumber and their login with them. 409 <c>Party.PhoneInUse</c> when they have a login and the
    /// new phone is another account's.
    /// </summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, SavePlumberRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// «اعمله حساب» → 201: a login with the plumber's phone (D17). 409 <c>Plumber.HasAccount</c>,
    /// <c>Plumber.Inactive</c>, <c>Plumber.PhoneHasAccount</c> (a merchant who is also a plumber keeps one login, D158).
    /// </summary>
    Task<Result<CreatedIdDto>> CreateAccountAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// «اعملهم حسابات» (D163): a login for each picked plumber who can have one, all in one transaction. The
    /// rest come back with the refusal of <see cref="CreateAccountAsync"/>; they don't stop the others.
    /// </summary>
    Task<Result<IReadOnlyList<PlumberAccountResultDto>>> CreateAccountsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    /// <summary>Deactivates a plumber, and suspends their login with the reason if they have one.</summary>
    Task<Result<CreatedIdDto>> DeactivateAsync(int id, DeactivatePlumberRequest request, CancellationToken cancellationToken = default);

    /// <summary>Brings a plumber back, and their login if they have one.</summary>
    Task<Result<CreatedIdDto>> ActivateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The plumber with this phone number, apart from <paramref name="exceptId"/>; null data when nobody.</summary>
    Task<Result<PlumberPhoneOwnerDto?>> PhoneOwnerAsync(string? phone, int? exceptId, CancellationToken cancellationToken = default);

    /// <summary>The list as Excel or PDF (D59).</summary>
    Task<Result<FileDownload>> ExportAsync(PlumberExportQuery query, CancellationToken cancellationToken = default);
}
