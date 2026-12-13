using Application.CommonPagination;
using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Domain.Common;

namespace Application.Services.contract.Finance;

/// <summary>
/// Manual journal entries, screen 38 and the journal list (contract M3 §2.3). Drafts are saved here
/// (the only writer of <c>JournalEntryDetails</c> besides the engine, drafts only); posting and
/// reversing go through <see cref="IJournalPostingService"/> (M3 §1.6).
/// </summary>
public interface IJournalEntryService
{
    /// <summary>The journal, newest first, with the filters of <paramref name="filters"/>.</summary>
    Task<Result<PagedResult<JournalEntryListItemDto>>> ListAsync(JournalEntryFilters filters, CancellationToken cancellationToken = default);

    /// <summary>The journal as Excel or PDF; more than 5000 rows is refused (D45).</summary>
    Task<Result<FileDownload>> ExportAsync(JournalEntryExportQuery query, CancellationToken cancellationToken = default);

    /// <summary>One entry with its lines and what the caller may do with it.</summary>
    Task<Result<JournalEntryDetailDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>A new manual draft, or saved and posted in one transaction when <c>post</c> is true.</summary>
    Task<Result<SavedJournalEntryDto>> CreateAsync(SaveJournalEntryRequest request, CancellationToken cancellationToken = default);

    /// <summary>A draft's new content (lines replaced), optionally posted in the same transaction.</summary>
    Task<Result<SavedJournalEntryDto>> UpdateAsync(int id, UpdateJournalEntryRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a draft with its lines.</summary>
    Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Posts a draft: it takes its <c>JE-</c> number and starts counting in balances.</summary>
    Task<Result<SavedJournalEntryDto>> PostAsync(int id, PostJournalEntryRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reverses a posted manual entry with a new entry dated today (D37, D110).</summary>
    Task<Result<SavedJournalEntryDto>> ReverseAsync(int id, ReverseJournalEntryRequest request, CancellationToken cancellationToken = default);
}
