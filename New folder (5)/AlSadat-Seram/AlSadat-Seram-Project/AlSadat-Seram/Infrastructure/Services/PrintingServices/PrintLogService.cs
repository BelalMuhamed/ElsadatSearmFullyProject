using Application.DTOs.Printing;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Printing;
using Domain.Entities.Printing;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.PrintingServices;

/// <summary>Writes and reads <c>PrintLogs</c> (F12): «آخر طباعة» and the last paper size per user and form.</summary>
public sealed class PrintLogService(
    AppDbContext context,
    ICurrentUserService currentUser,
    TimeProvider clock) : IPrintLogService
{
    /// <inheritdoc />
    public async Task LogAsync(PrintTemplate template, DocumentType documentType, int documentId, PaperSize paperSize,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var userName = await context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken);

        context.PrintLogs.Add(new PrintLog
        {
            Template = template,
            DocumentType = documentType,
            DocumentId = documentId,
            PaperSize = paperSize,
            PrintedBy = userId,
            PrintedByName = Truncate(userName, PrintLog.UserNameMaxLength),
            PrintedAt = clock.GetUtcNow().UtcDateTime
        });
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PrintLogItemDto>> GetLatestPerTemplateAsync(DocumentType documentType, int documentId,
        CancellationToken cancellationToken = default)
    {
        var latest = await context.PrintLogs
            .Where(p => p.DocumentType == documentType && p.DocumentId == documentId)
            .GroupBy(p => p.Template)
            .Select(g => g
                .OrderByDescending(p => p.PrintedAt)
                .ThenByDescending(p => p.Id)
                .Select(p => new PrintLogItemDto(p.Template, p.PaperSize, p.PrintedByName, p.PrintedAt))
                .First())
            .ToListAsync(cancellationToken);

        return latest.OrderByDescending(p => p.PrintedAt).ToList();
    }

    /// <inheritdoc />
    public async Task<PaperSize?> GetLastPaperSizeAsync(PrintTemplate template, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        return await context.PrintLogs
            .Where(p => p.PrintedBy == userId && p.Template == template)
            .OrderByDescending(p => p.PrintedAt)
            .ThenByDescending(p => p.Id)
            .Select(p => (PaperSize?)p.PaperSize)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static string? Truncate(string? value, int maxLength)
        => value is { Length: > 0 } && value.Length > maxLength ? value[..maxLength] : value;
}
