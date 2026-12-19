using Application.CommonPagination;
using Application.DTOs.Authorization;
using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Application.DTOs.Parties;
using Application.DTOs.Users;
using Domain.Common;

namespace Application.Services.contract.Parties;

/// <summary>
/// Customers, screens 26 and 27 (contract M5 §2.1). Money is returned only to holders of
/// <c>Sales.Customers.ViewBalance</c>; the balance filter answers 403 without it.
/// </summary>
public interface ICustomerService
{
    /// <summary>One page of customers, by name.</summary>
    Task<Result<PagedResult<CustomerListItemDto>>> ListAsync(CustomerListQuery query, CancellationToken cancellationToken = default);

    /// <summary>One customer's file.</summary>
    Task<Result<CustomerDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// A new customer with their login (D17) and chart account, all in one transaction → 201. 400
    /// <c>Party.InvalidPhone</c>; 409 <c>Customer.PhoneTaken</c> / <c>Party.PhoneInUse</c>.
    /// </summary>
    Task<Result<CreatedIdDto>> AddAsync(SaveCustomerRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Edits a customer; their chart account follows the name. A new phone is their new login id and ends
    /// their sessions; a first password they never used is built again from the new phone and name.
    /// </summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, SaveCustomerRequest request, CancellationToken cancellationToken = default);

    /// <summary>Suspends the customer and their login with a reason (D157); their account still takes entries.</summary>
    Task<Result<CreatedIdDto>> SuspendAsync(int id, SuspendUserRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lets a suspended customer buy and sign in again.</summary>
    Task<Result<CreatedIdDto>> ReactivateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Who has this phone number, apart from customer <paramref name="exceptId"/>; null data when nobody.</summary>
    Task<Result<CustomerPhoneOwnerDto?>> PhoneOwnerAsync(string? phone, int? exceptId, CancellationToken cancellationToken = default);

    /// <summary>The customer's account statement (contract M3 §2.2).</summary>
    Task<Result<AccountStatementDto>> StatementAsync(int id, AccountStatementQuery query, CancellationToken cancellationToken = default);

    /// <summary>The statement as Excel or PDF.</summary>
    Task<Result<FileDownload>> ExportStatementAsync(int id, AccountStatementExportQuery query, CancellationToken cancellationToken = default);

    /// <summary>The statement printed on A4.</summary>
    Task<Result<FileDownload>> PrintStatementAsync(int id, AccountStatementPrintQuery query, CancellationToken cancellationToken = default);

    /// <summary>The list as Excel or PDF (D59); the balance column is left out without the permission.</summary>
    Task<Result<FileDownload>> ExportAsync(CustomerExportQuery query, CancellationToken cancellationToken = default);
}
