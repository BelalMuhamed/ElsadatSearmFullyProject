using Application.DTOs.Authorization;
using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Application.DTOs.Parties;
using Domain.Common;

namespace Application.Services.contract.Parties;

/// <summary>
/// Suppliers, screens 28 and 29 (contract M5 §2.2). Money is returned only to holders of
/// <c>Purchases.Suppliers.ViewBalance</c>; the balance filter answers 403 without it.
/// </summary>
public interface ISupplierService
{
    /// <summary>One page of suppliers, by name, and what we owe all of them.</summary>
    Task<Result<SupplierListDto>> ListAsync(SupplierListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Suppliers for a form or a filter (contract M6 §2.9): by name, at most 50, plus the one it already holds.</summary>
    Task<Result<IReadOnlyList<SupplierLookupDto>>> LookupAsync(SupplierLookupQuery query, CancellationToken cancellationToken = default);

    /// <summary>One supplier's file.</summary>
    Task<Result<SupplierDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// A new supplier with their chart account, in one transaction → 201. 400
    /// <c>Party.InvalidSupplierPhone</c>; 409 <c>Supplier.PhoneTaken</c>.
    /// </summary>
    Task<Result<CreatedIdDto>> AddAsync(SaveSupplierRequest request, CancellationToken cancellationToken = default);

    /// <summary>Edits a supplier; their chart account follows the name.</summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, SaveSupplierRequest request, CancellationToken cancellationToken = default);

    /// <summary>Takes a supplier out of new purchases, or puts them back; their account still takes entries.</summary>
    Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Who has this phone number, apart from supplier <paramref name="exceptId"/>; null data when nobody.</summary>
    Task<Result<SupplierPhoneOwnerDto?>> PhoneOwnerAsync(string? phone, int? exceptId, CancellationToken cancellationToken = default);

    /// <summary>The supplier's account statement (contract M3 §2.2).</summary>
    Task<Result<AccountStatementDto>> StatementAsync(int id, AccountStatementQuery query, CancellationToken cancellationToken = default);

    /// <summary>The statement as Excel or PDF.</summary>
    Task<Result<FileDownload>> ExportStatementAsync(int id, AccountStatementExportQuery query, CancellationToken cancellationToken = default);

    /// <summary>The statement printed on A4.</summary>
    Task<Result<FileDownload>> PrintStatementAsync(int id, AccountStatementPrintQuery query, CancellationToken cancellationToken = default);

    /// <summary>The list as Excel or PDF (D59); the balance column is left out without the permission.</summary>
    Task<Result<FileDownload>> ExportAsync(SupplierExportQuery query, CancellationToken cancellationToken = default);
}
