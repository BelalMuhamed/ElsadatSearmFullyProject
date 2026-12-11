using Application.DTOs.Audit;
using Domain.Enums;

namespace Application.Common;

/// <summary>
/// What changed in a user's permission exceptions, as the change log keeps it (screen 11's history):
/// a <c>Granted</c> and a <c>Revoked</c> line, each the sorted codes before and after.
/// </summary>
public static class PermissionExceptionChanges
{
    /// <summary>Only the lines that differ; an empty list is null.</summary>
    public static IReadOnlyList<AuditFieldChange> Between(
        IReadOnlyCollection<(PermissionOverrideKind Kind, string Code)> before,
        IReadOnlyCollection<(PermissionOverrideKind Kind, string Code)> after)
    {
        var changes = new List<AuditFieldChange>();
        Add("Granted", PermissionOverrideKind.Grant);
        Add("Revoked", PermissionOverrideKind.Revoke);
        return changes;

        void Add(string field, PermissionOverrideKind kind)
        {
            var (old, @new) = (Codes(before, kind), Codes(after, kind));
            if (old != @new)
                changes.Add(new AuditFieldChange(field, old, @new));
        }
    }

    private static string? Codes(IEnumerable<(PermissionOverrideKind Kind, string Code)> exceptions, PermissionOverrideKind kind)
    {
        var codes = string.Join(", ", exceptions.Where(e => e.Kind == kind).Select(e => e.Code).Order());
        return codes.Length == 0 ? null : codes;
    }
}
