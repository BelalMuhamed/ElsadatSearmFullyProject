namespace Application.DTOs.Authorization;

/// <summary>
/// <c>GET /api/me/permissions</c> (contract M1 §2.2): what the signed-in user may do, from the same
/// cache the permission checks read. The frontend asks for it after sign-in and after every refresh.
/// </summary>
/// <param name="isSuperAdmin">Holds every permission; <paramref name="permissions"/> is empty then.</param>
/// <param name="mustChangePassword">Only the change-password screen is open (D17).</param>
/// <param name="permissions">The effective permission codes.</param>
public sealed record MyPermissionsDto(bool isSuperAdmin, bool mustChangePassword, IReadOnlyList<string> permissions);
