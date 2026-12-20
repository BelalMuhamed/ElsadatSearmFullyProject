using Application.DTOs.Loyalty;
using Domain.Common;

namespace Application.Services.contract.Loyalty;

/// <summary>Reads the points tab of a customer's and a plumber's file (contract M5 §2.1, §2.3).</summary>
public interface ILoyaltyPointsService
{
    /// <summary>The customer's points; 404 <c>Customer.NotFound</c>.</summary>
    Task<Result<LoyaltyPointsDto>> ForCustomerAsync(int customerId, LoyaltyPointsQuery query, CancellationToken cancellationToken = default);

    /// <summary>The plumber's points; 404 <c>Plumber.NotFound</c>.</summary>
    Task<Result<LoyaltyPointsDto>> ForPlumberAsync(int plumberId, LoyaltyPointsQuery query, CancellationToken cancellationToken = default);
}
