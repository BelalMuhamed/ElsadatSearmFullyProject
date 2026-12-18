using Application.DTOs.Import;

namespace Application.DTOs.Inventory;

/// <summary>What confirming an opening-stock import did (contract M4 §2.3).</summary>
/// <param name="Added">Rows added.</param>
/// <param name="Skipped">Rows left out, with their reasons.</param>
/// <param name="JournalEntryNumber">The one opening entry's number; null when every added row cost zero.</param>
public sealed record OpeningStockImportResultDto(int Added, IReadOnlyList<ImportRowDto> Skipped, string? JournalEntryNumber);
