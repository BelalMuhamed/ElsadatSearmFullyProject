using Application.Common;
using Domain.Enums;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Reading the stored before → after values (contract M2 §2.6).</summary>
public class AuditChangeReaderTests
{
    [Fact]
    public void Values_of_every_json_type_are_read()
    {
        var changes = AuditChangeReader.Read(
            """[{"field":"Price","old":490,"new":520.50},{"field":"IsActive","old":true,"new":false},{"field":"Phone","old":null,"new":"0100"}]""");

        Assert.Equal(["Price", "IsActive", "Phone"], changes.Select(c => c.Field));
        Assert.Equal(("490", "520.50"), (Text(changes[0].Old), Text(changes[0].New)));
        Assert.Equal((null, "0100"), (Text(changes[2].Old), Text(changes[2].New)));
    }

    [Fact]
    public void An_enum_number_becomes_its_name()
    {
        var change = AuditChangeReader.Read("""[{"field":"Status","old":1,"new":2}]""").Single();

        Assert.Equal("Suspended", AuditChangeReader.Text(change.New, typeof(UserStatus)));
    }

    [Fact]
    public void A_line_without_changes_has_none() => Assert.Empty(AuditChangeReader.Read(null));

    private static string? Text(System.Text.Json.JsonElement value) => AuditChangeReader.Text(value, enumType: null);
}
