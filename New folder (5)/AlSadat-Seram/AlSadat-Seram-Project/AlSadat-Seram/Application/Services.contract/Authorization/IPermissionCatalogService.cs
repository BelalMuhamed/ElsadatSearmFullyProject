using Application.DTOs.Authorization;
using Domain.Common;

namespace Application.Services.contract.Authorization;

/// <summary>Read-only access to the fixed permission matrix (D71).</summary>
public interface IPermissionCatalogService
{
    /// <summary>Modules → screens → cells, names in the request's language (contract M1 §2.4).</summary>
    Task<Result<PermissionCatalogResponse>> GetCatalogAsync(CancellationToken ct = default);
}
