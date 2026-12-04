using Application.DTOs.Authorization;
using Application.Services.contract.Authorization;
using Application.Services.contract.LocalizationService;
using Application.Common;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Net;

namespace Infrastructure.Services.Authorization;

/// <summary>
/// The permission matrix (contract M1 §2.4). It only changes with a deploy (D71), so each language's
/// answer stays in memory for the life of the process.
/// </summary>
public sealed class PermissionCatalogService(AppDbContext context, IMemoryCache cache, ILocalizationService localization)
    : IPermissionCatalogService
{
    /// <inheritdoc />
    public async Task<Result<PermissionCatalogResponse>> GetCatalogAsync(CancellationToken ct = default)
    {
        var language = localization.CurrentLanguage;
        var catalog = await cache.GetOrCreateAsync($"permission-catalog:{language}", _ => ReadCatalogAsync(language, ct));
        return Result<PermissionCatalogResponse>.Success(catalog!, HttpStatusCode.OK);
    }

    private async Task<PermissionCatalogResponse> ReadCatalogAsync(string language, CancellationToken ct)
    {
        var rows = await context.Permissions
            .AsNoTracking()
            .OrderBy(p => p.Screen.Module.SortOrder)
            .ThenBy(p => p.Screen.SortOrder)
            .ThenBy(p => p.Action)
            .Select(p => new
            {
                ModuleCode = p.Screen.Module.Code,
                ModuleNameAr = p.Screen.Module.NameAr,
                ModuleNameEn = p.Screen.Module.NameEn,
                ScreenCode = p.Screen.Code,
                ScreenNameAr = p.Screen.NameAr,
                ScreenNameEn = p.Screen.NameEn,
                Permission = new CatalogPermissionDto(p.Id, p.Action, p.Code, p.IsSensitive, p.IsBaseline)
            })
            .ToListAsync(ct);

        var modules = rows
            .GroupBy(r => new { r.ModuleCode, r.ModuleNameAr, r.ModuleNameEn })
            .Select(module => new CatalogModuleDto(
                module.Key.ModuleCode,
                LocalizedNames.Pick(module.Key.ModuleNameAr, module.Key.ModuleNameEn, language),
                module
                    .GroupBy(r => new { r.ScreenCode, r.ScreenNameAr, r.ScreenNameEn })
                    .Select(screen => new CatalogScreenDto(
                        screen.Key.ScreenCode,
                        LocalizedNames.Pick(screen.Key.ScreenNameAr, screen.Key.ScreenNameEn, language),
                        screen.Select(r => r.Permission).ToList()))
                    .ToList()))
            .ToList();

        return new PermissionCatalogResponse(Enum.GetNames<PermissionAction>(), modules);
    }
}
