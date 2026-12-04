using AlSadat_Seram.Api.Responses;
using Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net;

namespace AlSadat_Seram.Api.Filters;

/// <summary>
/// Marks an action that a user may still call while they must change their initial password
/// (change password, logout).
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class AllowWhilePasswordChangeRequiredAttribute : Attribute
{
}

/// <summary>
/// Blocks every authenticated request of a user who must change their password (the column, read
/// per request from the cache, D3) with 403 <c>Auth.PasswordChangeRequired</c>, except actions marked with
/// <see cref="AllowWhilePasswordChangeRequiredAttribute"/> or <c>[AllowAnonymous]</c>.
/// </summary>
public sealed class PasswordChangeRequiredFilter(ApiErrorWriter errorWriter) : IAuthorizationFilter
{
    /// <inheritdoc />
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (RequestAccess.Get(context.HttpContext)?.MustChangePassword != true)
            return;

        var metadata = context.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<AllowWhilePasswordChangeRequiredAttribute>().Any() ||
            metadata.OfType<IAllowAnonymous>().Any())
            return;

        var result = errorWriter.Create(context.HttpContext, HttpStatusCode.Forbidden, "Auth.PasswordChangeRequired");
        context.Result = new ObjectResult(result) { StatusCode = StatusCodes.Status403Forbidden };
    }
}
