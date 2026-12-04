using Domain.Enums;
using System.Text.Json.Serialization;

namespace Application.DTOs.Authorization;

/// <summary><c>GET /api/permission-catalog</c> (contract M1 §2.4): the matrix every permission screen draws.</summary>
/// <param name="actions">The matrix columns in order, by <see cref="PermissionAction"/> name.</param>
/// <param name="modules">Modules → screens → the cells that exist.</param>
public sealed record PermissionCatalogResponse(IReadOnlyList<string> actions, IReadOnlyList<CatalogModuleDto> modules);

/// <summary>A module with its screens; the name in the request's language.</summary>
public sealed record CatalogModuleDto(string code, string name, IReadOnlyList<CatalogScreenDto> screens);

/// <summary>A matrix row; a missing action has no meaning for the screen.</summary>
public sealed record CatalogScreenDto(string code, string name, IReadOnlyList<CatalogPermissionDto> permissions);

/// <summary>A matrix cell.</summary>
/// <param name="isSensitive">▲ on screens 12 and 13.</param>
/// <param name="isBaseline">Held by everyone, locked: not a tickable cell.</param>
public sealed record CatalogPermissionDto(
    int id,
    [property: JsonConverter(typeof(JsonStringEnumConverter<PermissionAction>))] PermissionAction action,
    string code,
    bool isSensitive,
    bool isBaseline);
