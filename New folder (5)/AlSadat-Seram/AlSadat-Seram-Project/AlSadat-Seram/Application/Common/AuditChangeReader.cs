using System.Text.Json;

namespace Application.Common;

/// <summary>One field's change as the log stores it.</summary>
/// <param name="Field">The property's name.</param>
/// <param name="Old">The value before, in its JSON type.</param>
/// <param name="New">The value after.</param>
public sealed record StoredAuditChange(string Field, JsonElement Old, JsonElement New);

/// <summary>
/// Reads <c>AuditEntry.Changes</c>. The log keeps each value in its own JSON type (number, boolean,
/// text), so reading it as text alone fails on the first number (contract M2 §2.6).
/// </summary>
public static class AuditChangeReader
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>The changes; empty when the line has none.</summary>
    /// <param name="json">The column's value.</param>
    public static IReadOnlyList<StoredAuditChange> Read(string? json)
        => json is null ? [] : JsonSerializer.Deserialize<List<StoredAuditChange>>(json, Options) ?? [];

    /// <summary>A value as text: null stays null, an enum number becomes its member's name.</summary>
    /// <param name="value">The stored value.</param>
    /// <param name="enumType">The property's enum, or null when it isn't one.</param>
    public static string? Text(JsonElement value, Type? enumType) => value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Number when enumType is not null && value.TryGetInt64(out var number)
            => Enum.ToObject(enumType, number).ToString(),
        _ => value.GetRawText()
    };
}
