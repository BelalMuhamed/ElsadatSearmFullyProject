using Application.DTOs.Users;
using Application.Common;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Users;
using Domain.Common;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Services.AuthServices;
using Infrastructure.Services.Parties;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Infrastructure.Services.Users;

/// <inheritdoc cref="IMeService" />
public sealed partial class MeService(
    AppDbContext context,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    UserManager<ApplicationUser> userManager,
    TimeProvider clock) : IMeService
{
    private const string Required = "Common.Required";
    private const string InvalidValue = "Common.InvalidValue";
    private const string TooLong = "Common.TooLong";

    /// <inheritdoc />
    public async Task<Result<MyProfileDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var row = await context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Id, u.FullName, u.UserName, u.PhoneNumber, u.Email, u.UserType, u.IsSuperAdmin, u.LastLoginAt,
                CategoryAr = u.PermissionCategory == null ? null : u.PermissionCategory.NameAr,
                CategoryEn = u.PermissionCategory == null ? null : u.PermissionCategory.NameEn,
                Department = context.Employee
                    .Where(e => e.UserId == u.Id && e.Department != null)
                    .Select(e => e.Department!.NameAr)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null)
            return Result<MyProfileDto>.FailureKey("User.NotFound", HttpStatusCode.NotFound);

        return Result<MyProfileDto>.Success(new MyProfileDto(
            row.Id, row.FullName, row.UserName, row.PhoneNumber, row.Email, row.UserType,
            row.CategoryAr is null ? null : LocalizedNames.Pick(row.CategoryAr, row.CategoryEn, localization.CurrentLanguage),
            row.IsSuperAdmin, row.Department,
            row.LastLoginAt is { } at ? DateTime.SpecifyKind(at, DateTimeKind.Utc) : null));
    }

    /// <inheritdoc />
    public async Task<Result<UpdateMyProfileResultDto>> UpdateAsync(UpdateMyProfileRequest request, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return Result<UpdateMyProfileResultDto>.FailureKey("User.NotFound", HttpStatusCode.NotFound);

        // A customer or plumber signs in with their phone and may have no email (contract M5 §1.2).
        var signsInWithPhone = user.UserType is UserType.Customer or UserType.Plumber;
        var phone = signsInWithPhone ? PhoneNumbers.Normalize(request.phoneNumber) : request.phoneNumber.Trim();
        var userName = signsInWithPhone ? phone : request.userName.Trim();
        var email = request.email?.Trim() is { Length: > 0 } text ? text : null;
        var errors = new Dictionary<string, string[]>();
        if (signsInWithPhone ? !PhoneNumbers.IsMobile(phone) : !StaffPhone().IsMatch(phone))
            errors[nameof(request.phoneNumber)] = [signsInWithPhone ? "Party.InvalidPhone" : "User.InvalidPhone"];
        if (email is null && !OptionalEmailUserValidator.IsEmailOptional(user.UserType))
            errors[nameof(request.email)] = [Required];
        if (errors.Count > 0)
            return Result<UpdateMyProfileResultDto>.ValidationFailure(errors);

        var normalizedName = userManager.NormalizeName(userName);
        var normalizedEmail = userManager.NormalizeEmail(email);

        // Signing in matches the username case-insensitively, so «Mona» → «mona» is no new login id.
        var loginChanged = user.NormalizedUserName != normalizedName || user.PhoneNumber != phone;
        if (loginChanged)
        {
            if (string.IsNullOrEmpty(request.currentPassword))
                return Result<UpdateMyProfileResultDto>.ValidationFailure(
                    new Dictionary<string, string[]> { [nameof(request.currentPassword)] = [Required] });
            if (!await userManager.CheckPasswordAsync(user, request.currentPassword))
                return Result<UpdateMyProfileResultDto>.FailureKey("Auth.WrongPassword", HttpStatusCode.BadRequest);
        }

        var others = context.Users.Where(u => u.Id != userId);
        if (await others.AnyAsync(u => u.NormalizedUserName == normalizedName, cancellationToken))
            return Result<UpdateMyProfileResultDto>.FailureKey("User.UserNameTaken", HttpStatusCode.Conflict);
        if (await others.AnyAsync(u => u.PhoneNumber == phone, cancellationToken)
            // A plumber without a login may have it: two plumbers never share a number (M5 §1.4).
            || (user.UserType == UserType.Plumber && await context.Plumbers.AnyAsync(p => p.Phone == phone && p.UserId != userId, cancellationToken)))
            return Result<UpdateMyProfileResultDto>.FailureKey("User.PhoneTaken", HttpStatusCode.Conflict);
        if (normalizedEmail is not null && await others.AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken))
            return Result<UpdateMyProfileResultDto>.FailureKey("User.EmailTaken", HttpStatusCode.Conflict);

        user.UserName = userName;
        user.NormalizedUserName = normalizedName;
        user.PhoneNumber = phone;
        user.Email = email;
        user.NormalizedEmail = normalizedEmail;
        if (loginChanged)
            await UserSessions.EndAllAsync(context, user, RevokedReason.LoginIdChanged, clock.GetUtcNow().UtcDateTime, currentUser.IpAddress, cancellationToken);
        await PlumberAccountSync.ToPlumberAsync(context, user, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
        return Result<UpdateMyProfileResultDto>.SuccessKey(
            loginChanged ? "Me.SavedSignedOut" : "Me.Saved", new UpdateMyProfileResultDto(loginChanged));
    }

    /// <inheritdoc />
    public async Task<Result<MyPreferencesDto>> GetPreferencesAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var saved = await context.UserPreferences.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        return Result<MyPreferencesDto>.Success(ToDto(saved ?? new UserPreferences { UserId = userId }, isSaved: saved is not null));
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
        return Result<MyPreferencesDto>.SuccessKey("Preferences.Saved", ToDto(row, isSaved: true));
    }

    [GeneratedRegex(@"^\+?[0-9]{8,15}$")]
    private static partial Regex StaffPhone();

    private static MyPreferencesDto ToDto(UserPreferences row, bool isSaved) => new(
        isSaved,
        row.Language,
        row.Theme,
        row.Digits,
        row.DefaultPaper,
        row.LastPaperByDocument is { } papers
            ? JsonSerializer.Deserialize<Dictionary<string, string>>(papers) ?? []
            : new Dictionary<string, string>(),
        row.DashboardLayout is { } layout ? JsonDocument.Parse(layout).RootElement.Clone() : null);
}
