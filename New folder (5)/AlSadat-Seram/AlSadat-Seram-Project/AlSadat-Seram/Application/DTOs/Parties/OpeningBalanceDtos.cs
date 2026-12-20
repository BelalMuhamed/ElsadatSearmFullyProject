using Application.DTOs.Import;

namespace Application.DTOs.Parties;

/// <summary>Whose opening balances a file holds.</summary>
public enum OpeningBalanceParty
{
    Customers = 1,
    Suppliers = 2
}

/// <summary>What the valid rows add up to, shown before confirming: a wrong file is hard to undo (contract M5 §1.8).</summary>
/// <param name="Owes">What they owe us.</param>
/// <param name="Credit">What we owe them.</param>
/// <param name="Points">Opening points; always 0 for suppliers.</param>
public sealed record OpeningBalanceTotals(decimal Owes, decimal Credit, long Points);

/// <summary>The review of an opening-balances file, with its totals.</summary>
public sealed record OpeningBalancePreviewDto : ImportPreviewDto
{
    /// <summary>The engine's review plus the totals.</summary>
    public OpeningBalancePreviewDto(ImportPreviewDto preview, OpeningBalanceTotals totals) : base(preview)
    {
        TotalOwes = totals.Owes;
        TotalCredit = totals.Credit;
        TotalPoints = totals.Points;
    }

    /// <inheritdoc cref="OpeningBalanceTotals.Owes" />
    public decimal TotalOwes { get; }

    /// <inheritdoc cref="OpeningBalanceTotals.Credit" />
    public decimal TotalCredit { get; }

    /// <inheritdoc cref="OpeningBalanceTotals.Points" />
    public long TotalPoints { get; }
}

/// <summary>What confirming the file did.</summary>
/// <param name="Added">Rows added.</param>
/// <param name="Skipped">Rows left out, with their reasons.</param>
/// <param name="JournalEntryNumber">The one opening entry's number; null when the rows held points only.</param>
public sealed record OpeningBalanceImportResultDto(int Added, IReadOnlyList<ImportRowDto> Skipped, string? JournalEntryNumber);
