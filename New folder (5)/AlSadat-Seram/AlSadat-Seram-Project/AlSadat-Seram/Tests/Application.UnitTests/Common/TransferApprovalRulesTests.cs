using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Who moves goods at once, and how much an approver may let go (D146, D148) — pure, no DB.</summary>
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

    [Theory]
    [InlineData(0, true)]
    [InlineData(10, true)]
    [InlineData(20, true)]
    [InlineData(20.001, false)]
    [InlineData(-1, false)]
    [InlineData(1.2345, false)]
    public void An_approver_lets_go_from_zero_to_what_was_asked(double approved, bool valid)
        => Assert.Equal(valid, TransferApprovalRules.IsValidApproved((decimal)approved, 20));

    [Fact]
    public void A_missing_quantity_is_not_zero()
        => Assert.False(TransferApprovalRules.IsValidApproved(null, 20));
}
