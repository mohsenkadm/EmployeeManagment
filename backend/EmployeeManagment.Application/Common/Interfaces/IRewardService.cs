using EmployeeManagment.Application.DTOs;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface IRewardService
{
    /// <summary>Requires ViewRewards.</summary>
    Task<RewardPayoutListDto> GetPayoutsAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Requires ViewRewards (plus RecalculateRewards when forcing a recalculation).</summary>
    Task<AnnualRewardPayoutDto> CalculateAsync(CalculateRewardRequest request, CancellationToken cancellationToken = default);

    /// <summary>Calculates for all active employees that have no payout yet for the year. Returns the number created.</summary>
    Task<int> CalculateAllForYearAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Requires ApproveRewards.</summary>
    Task<AnnualRewardPayoutDto> ApproveAsync(int payoutId, CancellationToken cancellationToken = default);

    /// <summary>Requires PayRewards. Runs in a transaction.</summary>
    Task<RewardPaymentDto> PayAsync(int payoutId, PayRewardRequest request, CancellationToken cancellationToken = default);
}
