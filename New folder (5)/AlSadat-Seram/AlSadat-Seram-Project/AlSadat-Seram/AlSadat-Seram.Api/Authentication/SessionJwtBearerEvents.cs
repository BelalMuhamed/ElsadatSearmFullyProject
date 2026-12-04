using AlSadat_Seram.Api.Hubs;
using AlSadat_Seram.Api.Responses;
using Application.Services.contract.Authorization;
using Domain.Common;
using Infrastructure.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;

namespace AlSadat_Seram.Api.Authentication;

/// <summary>
/// Checks every request that carries a valid token against the user's current access (D3, D76): the
/// token's stamp must still be the user's and the account must be active, else 401
/// <c>Auth.SessionExpired</c>. Covers every <c>[Authorize]</c> endpoint, with or without a permission
/// code, and the SignalR hub. The access read here is kept for the rest of the request
/// (<see cref="RequestAccess"/>).
/// </summary>
public sealed class SessionJwtBearerEvents(IUserAccessService userAccess, ApiErrorWriter errorWriter) : JwtBearerEvents
{
    /// <summary>The message key when the session has ended.</summary>
    public const string SessionExpiredKey = "Auth.SessionExpired";

    private static readonly object SessionEnded = new();

    /// <inheritdoc />
    public override Task MessageReceived(MessageReceivedContext context)
    {
        // SignalR can't send headers on WebSockets: the hub's client sends the token as
        // access_token (D5). Read it there only, never on the API routes.
        var token = context.Request.Query["access_token"];
        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments(NotificationsHub.Path))
            context.Token = token;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override async Task TokenValidated(TokenValidatedContext context)
    {
        var principal = context.Principal;
        var userId = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                     ?? principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        var stamp = principal?.FindFirst(AppClaimTypes.SecurityStamp)?.Value;

        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(stamp))
        {
            End(context);
            return;
        }

        var cancellationToken = context.HttpContext.RequestAborted;
        var access = await userAccess.GetAsync(userId, cancellationToken);

        // A token newer than the cached entry (the stamp changed, e.g. a new password): read again
        // once, so a fresh session is never refused by a stale cache. An old token stays refused.
        if (access is not null && access.SecurityStamp != stamp)
        {
            await userAccess.InvalidateAsync([userId], cancellationToken);
            access = await userAccess.GetAsync(userId, cancellationToken);
        }

        if (access is null || !access.IsActive || access.SecurityStamp != stamp)
        {
            End(context);
            return;
        }

        RequestAccess.Set(context.HttpContext, access);
    }

    /// <inheritdoc />
    public override async Task Challenge(JwtBearerChallengeContext context)
    {
        if (!context.HttpContext.Items.ContainsKey(SessionEnded))
            return;

        context.HandleResponse();
        await errorWriter.WriteAsync(context.HttpContext, HttpStatusCode.Unauthorized, SessionExpiredKey);
    }

    private static void End(TokenValidatedContext context)
    {
        context.HttpContext.Items[SessionEnded] = true;
        context.Fail(SessionExpiredKey);
    }
}
