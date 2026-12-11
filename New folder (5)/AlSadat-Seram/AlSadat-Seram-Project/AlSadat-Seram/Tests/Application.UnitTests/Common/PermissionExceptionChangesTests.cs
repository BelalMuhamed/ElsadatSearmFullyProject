using Application.Common;
using Application.DTOs.Audit;
using Domain.Enums;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Unit tests for <see cref="PermissionExceptionChanges"/> — pure, no DB.</summary>
public class PermissionExceptionChangesTests
{
    [Fact]
    public void Lists_the_codes_before_and_after_sorted()
        => Assert.Equal(
            [new AuditFieldChange("Granted", "A, B", "B")],
            PermissionExceptionChanges.Between(
                [(PermissionOverrideKind.Grant, "B"), (PermissionOverrideKind.Grant, "A"), (PermissionOverrideKind.Revoke, "C")],
                [(PermissionOverrideKind.Revoke, "C"), (PermissionOverrideKind.Grant, "B")]));

    [Fact]
    public void No_exceptions_left_is_null_not_empty()
        => Assert.Equal(
            [new AuditFieldChange("Granted", null, "A"), new AuditFieldChange("Revoked", "C", null)],
            PermissionExceptionChanges.Between([(PermissionOverrideKind.Revoke, "C")], [(PermissionOverrideKind.Grant, "A")]));

    [Fact]
    public void The_same_exceptions_are_no_change()
        => Assert.Empty(PermissionExceptionChanges.Between([(PermissionOverrideKind.Grant, "A")], [(PermissionOverrideKind.Grant, "A")]));
}
