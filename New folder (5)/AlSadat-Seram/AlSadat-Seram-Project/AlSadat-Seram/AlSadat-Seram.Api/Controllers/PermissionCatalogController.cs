using Application.Services.contract.Authorization;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>The permission matrix that screens 11, 12 and 13 draw (contract M1 §2.4).</summary>
[Route("api/permission-catalog")]
[Authorize(Policy = PermissionPolicies.CatalogRead)]
public sealed class PermissionCatalogController(
    IPermissionCatalogService catalog,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Modules → screens → cells, names in the request's language.</summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => HandleResult(await catalog.GetCatalogAsync(cancellationToken));
}
