using Application.DTOs.Authorization;
using Application.Services.contract.Authorization;
using Domain.Common;
using Domain.Entities.Authorization;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Authorization
{
    /// <summary>
    /// The old catalog read (<c>GET api/Permission/catalog</c>), kept on the matrix shape until
    /// <c>GET /api/permission-catalog</c> (contract M1 §2.4) replaces it.
    /// </summary>
    public class PermissionCatalogService : IPermissionCatalogService
    {
        private readonly AppDbContext _context;

        public PermissionCatalogService(AppDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc />
        public async Task<Result<PermissionCatalogDto>> GetCatalogAsync(CancellationToken ct = default)
        {
            var dto = new PermissionCatalogDto { modules = await ReadModulesAsync(_context, ct) };
            return Result<PermissionCatalogDto>.Success(dto, HttpStatusCode.OK);
        }

        /// <summary>
        /// Every module with its permissions in matrix order (module, screen, action). A permission's
        /// <c>name</c> is its screen's Arabic name; its code carries the action.
        /// </summary>
        internal static async Task<List<ModulePermissionsDto>> ReadModulesAsync(AppDbContext context, CancellationToken ct)
        {
            var permissions = await context.Set<Permission>()
                .AsNoTracking()
                .OrderBy(p => p.Screen.Module.SortOrder)
                .ThenBy(p => p.Screen.SortOrder)
                .ThenBy(p => p.Action)
                .Select(p => new
                {
                    ModuleId = p.Screen.ModuleId,
                    ModuleName = p.Screen.Module.NameAr,
                    Permission = new PermissionDto
                    {
                        id = p.Id,
                        name = p.Screen.NameAr,
                        qualifiedName = p.Code
                    }
                })
                .ToListAsync(ct);

            return permissions
                .GroupBy(p => new { p.ModuleId, p.ModuleName })
                .Select(module => new ModulePermissionsDto
                {
                    moduleId = module.Key.ModuleId,
                    moduleName = module.Key.ModuleName,
                    permissions = module.Select(p => p.Permission).ToList()
                })
                .ToList();
        }
    }
}
