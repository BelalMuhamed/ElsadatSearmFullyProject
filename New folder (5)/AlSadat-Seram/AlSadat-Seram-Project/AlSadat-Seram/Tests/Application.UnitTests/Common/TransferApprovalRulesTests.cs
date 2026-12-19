using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Who moves goods at once (D146) — pure, no DB.</summary>
public class TransferApprovalRulesTests
{
    private const string Keeper = "keeper";
    private const string Other = "other";

    [Fact]
    public void The_source_keeper_transfers_at_once()
        => Assert.True(TransferApprovalRules.CanTransferAtOnce(Keeper, Keeper, canApprove: false));

    [Theory]
    [InlineData(Keeper)]
    [InlineData(null)] // a warehouse without a keeper
    public void Anyone_else_has_to_ask(string? keeper)
        => Assert.False(TransferApprovalRules.CanTransferAtOnce(keeper, Other, canApprove: false));

    [Theory]
    [InlineData(Keeper)]
    [InlineData(null)]
    public void A_transfers_approver_never_asks(string? keeper)
        => Assert.True(TransferApprovalRules.CanTransferAtOnce(keeper, Other, canApprove: true));
}
