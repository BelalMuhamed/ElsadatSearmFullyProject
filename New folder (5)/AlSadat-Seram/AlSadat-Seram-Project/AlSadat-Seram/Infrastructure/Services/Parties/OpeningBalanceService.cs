using Application.DTOs.Files;
using Application.DTOs.Parties;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.Finance;
using Application.Services.contract.Import;
using Application.Services.contract.Loyalty;
using Application.Services.contract.Parties;
using Domain.Common;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Parties;

/// <inheritdoc cref="IOpeningBalanceService" />
public sealed class OpeningBalanceService(
    AppDbContext context,
    IImportService import,
    IJournalPostingService journal,
    ILoyaltyLedger loyalty,
    IAuditTrail auditTrail,
    TimeProvider clock) : IOpeningBalanceService
{
    /// <inheritdoc />
    public Task<Result<FileDownload>> TemplateAsync(OpeningBalanceParty party, CancellationToken cancellationToken = default)
        => import.TemplateAsync(Definition(party), cancellationToken);

    /// <inheritdoc />
    public async Task<Result<OpeningBalancePreviewDto>> PreviewAsync(
        OpeningBalanceParty party, AttachmentUpload file, CancellationToken cancellationToken = default)
    {
        var definition = Definition(party);
        var preview = await import.PreviewAsync(definition, file, cancellationToken);
        return preview.IsSuccess
            ? Result<OpeningBalancePreviewDto>.Success(new OpeningBalancePreviewDto(preview.Data!, definition.Totals()))
            : Result<OpeningBalancePreviewDto>.FailureFrom(preview);
    }

    /// <inheritdoc />
    public async Task<Result<OpeningBalanceImportResultDto>> ImportAsync(
        OpeningBalanceParty party, AttachmentUpload file, CancellationToken cancellationToken = default)
    {
        var definition = Definition(party);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await LockParentAsync(party, cancellationToken);

        // The engine joins this transaction, so its checks run after the lock.
        var result = await import.ImportAsync(definition, file, cancellationToken);
        if (!result.IsSuccess)
            return Result<OpeningBalanceImportResultDto>.FailureFrom(result);
        await transaction.CommitAsync(cancellationToken);

        var entryNumber = definition.JournalEntryNumber;
        return new Result<OpeningBalanceImportResultDto>
        {
            IsSuccess = true,
            StatusCode = HttpStatusCode.OK,
            MessageKey = entryNumber is null ? "OpeningBalance.PointsImported" : "OpeningBalance.Imported",
            MessageArgs = entryNumber is null ? [] : [entryNumber],
            Data = new OpeningBalanceImportResultDto(result.Data!.Added, result.Data.Skipped, entryNumber)
        };
    }

    /// <inheritdoc />
    public Task<Result<FileDownload>> ErrorsFileAsync(OpeningBalanceParty party, AttachmentUpload file, CancellationToken cancellationToken = default)
        => import.ErrorsFileAsync(Definition(party), file, cancellationToken);

    private OpeningBalanceImportDefinition Definition(OpeningBalanceParty party)
        => new(context, journal, loyalty, auditTrail, clock, party);

    /// <summary>
    /// Holds the parent account's row until the transaction ends. Without it, two people confirming the same
    /// file together would both find the parties without entries and double every balance. An explicit hint,
    /// as the database reads row versions (RCSI) otherwise.
    /// </summary>
    private async Task LockParentAsync(OpeningBalanceParty party, CancellationToken cancellationToken)
    {
        var code = OpeningBalanceImportDefinition.ParentOf(party);
        var id = await context.Accounts.Where(a => a.SystemCode == code).Select(a => a.Id).SingleAsync(cancellationToken);
        await context.Database
            .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [dbo].[Accounts] WITH (XLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {id}")
            .ToListAsync(cancellationToken);
    }
}
