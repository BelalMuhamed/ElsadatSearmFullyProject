using Application.DTOs.Users;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Users;
using Domain.Common;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Infrastructure.Services.Users;

/// <inheritdoc cref="IMeService" />
public sealed class MeService(
    AppDbContext context,
    ICurrentUserService currentUser,
    TimeProvider clock) : IMeService
{
    private const string InvalidValue = "Common.InvalidValue";
    private const string TooLong = "Common.TooLong";

    /// <inheritdoc />
    public async Task<Result<MyPreferencesDto>> GetPreferencesAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var saved = await context.UserPreferences.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        return Result<MyPreferencesDto>.Success(ToDto(saved ?? new UserPreferences { UserId = userId }));
    }

    /// <inheritdoc />
    public async Task<Result<MyPreferencesDto>> UpdatePreferencesAsync(UpdateMyPreferencesRequest request, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        string? lastPaper = null;
        if (request.lastPaperByDocument is { } papers)
        {
            var normalized = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var (document, paper) in papers)
            {
                if (!Enum.TryParse<DocumentType>(document, ignoreCase: false, out var type) || !Enum.IsDefined(type) || int.TryParse(document, out _)
                    || !Enum.TryParse<PaperSize>(paper, ignoreCase: false, out var size) || !Enum.IsDefined(size) || int.TryParse(paper, out _))
                {
                    errors[nameof(request.lastPaperByDocument)] = [InvalidValue];
                    break;
                }
                normalized[type.ToString()] = size.ToString();
            }
            lastPaper = JsonSerializer.Serialize(normalized);
            if (!errors.ContainsKey(nameof(request.lastPaperByDocument)) && lastPaper.Length > UserPreferences.LastPaperByDocumentMaxLength)
                errors[nameof(request.lastPaperByDocument)] = [TooLong];
        }

        string? layout = null;
        if (request.dashboardLayout is { } element)
        {
            if (element.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
                errors[nameof(request.dashboardLayout)] = [InvalidValue];
            else if ((layout = element.GetRawText()).Length > UserPreferences.DashboardLayoutMaxLength)
                errors[nameof(request.dashboardLayout)] = [TooLong];
        }

        if (errors.Count > 0)
            return Result<MyPreferencesDto>.ValidationFailure(errors);

        var userId = currentUser.RequireUserId();
        var row = await context.UserPreferences.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (row is null)
        {
            row = new UserPreferences { UserId = userId };
            context.UserPreferences.Add(row);
        }

        if (request.language is { } language) row.Language = language;
        if (request.theme is { } theme) row.Theme = theme;
        if (request.digits is { } digits) row.Digits = digits;
        if (request.defaultPaper is { } defaultPaper) row.DefaultPaper = defaultPaper;
        if (lastPaper is not null) row.LastPaperByDocument = lastPaper;
        if (layout is not null) row.DashboardLayout = layout;
        row.UpdatedAt = clock.GetUtcNow().UtcDateTime;

        await context.SaveChangesAsync(cancellationToken);
        return Result<MyPreferencesDto>.SuccessKey("Preferences.Saved", ToDto(row));
    }

    private static MyPreferencesDto ToDto(UserPreferences row) => new(
        row.Language,
        row.Theme,
        row.Digits,
        row.DefaultPaper,
        row.LastPaperByDocument is { } papers
            ? JsonSerializer.Deserialize<Dictionary<string, string>>(papers) ?? []
            : new Dictionary<string, string>(),
        row.DashboardLayout is { } layout ? JsonDocument.Parse(layout).RootElement.Clone() : null);
}
