namespace Infrastructure.Services.Users;

/// <summary>
/// The <c>Payload</c> of a <c>PasswordReset</c> request: <c>{"userId":"…"}</c>, always written the same
/// way so a pending request is found by comparing the text, also inside a query (contract M1 §1.6).
/// User ids are GUID strings, so nothing in them needs escaping.
/// </summary>
internal static class PasswordResetPayload
{
    /// <summary>The text before the id.</summary>
    public const string Prefix = "{\"userId\":\"";

    /// <summary>The text after the id.</summary>
    public const string Suffix = "\"}";

    public static string Write(string userId) => Prefix + userId + Suffix;

    /// <summary>The user id, or null for a payload this type never writes.</summary>
    public static string? Read(string? payload)
    {
        if (payload is null)
            return null;
        using var json = System.Text.Json.JsonDocument.Parse(payload);
        return json.RootElement.TryGetProperty("userId", out var id) && id.ValueKind == System.Text.Json.JsonValueKind.String
            ? id.GetString()
            : null;
    }
}
