using Application.CommonPagination;
using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Application.DTOs.Settings;
using Domain.Common;

namespace Application.Services.contract.Finance;

/// <summary>The chart of accounts, screen 39 (contract M3 §2.1).</summary>
public interface IAccountService
{
    /// <summary>
    /// Every account, inactive ones too, flat in code order with its balance (posted lines, its
    /// sub-accounts included). With <paramref name="search"/>: the matches and the parents on their way.
    /// </summary>
    Task<Result<IReadOnlyList<AccountTreeItemDto>>> TreeAsync(string? search, CancellationToken cancellationToken = default);

    /// <summary>One account's panel, with the reason behind every button that is locked.</summary>
    Task<Result<AccountDetailDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>A sub-account; its code and type come from its parent.</summary>
    Task<Result<CreatedAccountDto>> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken = default);

    /// <summary>New names; the code, type and parent never change. A party's account is renamed from the party.</summary>
    Task<Result<bool>> RenameAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Stops new entries on a manual account with a zero balance and no active sub-account.</summary>
    Task<Result<bool>> DeactivateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Takes entries again, once its parent is active.</summary>
    Task<Result<bool>> ActivateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The whole tree as Excel or PDF, names indented by depth.</summary>
    Task<Result<FileDownload>> ExportTreeAsync(AccountTreeExportQuery query, CancellationToken cancellationToken = default);

    /// <summary>A form's account list (<c>GET /api/lookups/accounts</c>): active leaves in code order, at most 50.</summary>
    Task<Result<IReadOnlyList<AccountLookupDto>>> LookupAsync(AccountLookupQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// A new customer's, supplier's or rep's own account, saved inside the caller's transaction (M5, M6, M11).
    /// The caller stores the id in the party's <c>AccountId</c> / <c>CustodyAccountId</c>.
    /// </summary>
    /// <returns>The new account's id.</returns>
    Task<int> CreatePartyAccountAsync(PartyAccountParent parent, string nameAr, string? nameEn, CancellationToken cancellationToken = default);

    /// <summary>
    /// <see cref="CreatePartyAccountAsync"/> for an import: the codes are taken once and all the accounts are
    /// saved together, instead of reading every sibling code for each one.
    /// </summary>
    /// <param name="parent">Whose accounts.</param>
    /// <param name="names">One Arabic name per account.</param>
    /// <param name="cancellationToken">Cancels the database calls.</param>
    /// <returns>The new accounts' ids, in the order of <paramref name="names"/>.</returns>
    Task<IReadOnlyList<int>> CreatePartyAccountsAsync(PartyAccountParent parent, IReadOnlyList<string> names, CancellationToken cancellationToken = default);

    /// <summary>The party was renamed: its account follows.</summary>
    Task RenamePartyAccountAsync(int accountId, string nameAr, string? nameEn, CancellationToken cancellationToken = default);

    /// <summary>The party was suspended or reactivated: its account follows, whatever its balance (it may still owe).</summary>
    Task SetPartyAccountActiveAsync(int accountId, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>
    /// An account's statement (contract M3 §2.2): the opening balance before <paramref name="from"/>, then
    /// the posted lines in date order with a running balance computed in SQL, right on any page (C14).
    /// A parent account sums its whole subtree. Also used by the customer and supplier files (M5, M6).
    /// </summary>
    /// <param name="accountId">The account.</param>
    /// <param name="from">First date; default the first day of this month.</param>
    /// <param name="to">Last date; default today. Before <paramref name="from"/> → <c>Common.InvalidDateRange</c>.</param>
    /// <param name="page">The page of lines.</param>
    /// <param name="cancellationToken">Cancels the reads.</param>
    Task<Result<AccountStatementDto>> GetStatementAsync(int accountId, DateOnly? from, DateOnly? to, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>The statement as Excel or PDF: «رصيد أول المدة» first, the totals last; more than 5000 lines is refused.</summary>
    Task<Result<FileDownload>> ExportStatementAsync(int accountId, AccountStatementExportQuery query, CancellationToken cancellationToken = default);

    /// <summary>The statement printed on A4 with the company header, logged in the print history.</summary>
    Task<Result<FileDownload>> PrintStatementAsync(int accountId, AccountStatementPrintQuery query, CancellationToken cancellationToken = default);
}
