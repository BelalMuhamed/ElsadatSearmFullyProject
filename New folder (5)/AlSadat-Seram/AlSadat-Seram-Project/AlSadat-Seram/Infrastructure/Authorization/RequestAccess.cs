using Application.Services.contract.Authorization;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Authorization;

/// <summary>
/// The current request's <see cref="UserAccess"/>, read once when its token is validated (D76) and
/// kept in <see cref="HttpContext.Items"/> for the permission handler, the filters and the services.
/// </summary>
public static class RequestAccess
{
    private static readonly object Key = new();

    /// <summary>Keeps the access read for this request.</summary>
    public static void Set(HttpContext context, UserAccess access) => context.Items[Key] = access;

    /// <summary>The access read for this request; null when it carries no valid session.</summary>
    public static UserAccess? Get(HttpContext? context) =>
        context?.Items.TryGetValue(Key, out var access) == true ? access as UserAccess : null;
}
