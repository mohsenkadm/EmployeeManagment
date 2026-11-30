using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RewardsController : ControllerBase
{
    private readonly IRewardService _rewards;

    public RewardsController(IRewardService rewards)
    {
        _rewards = rewards;
    }

    /// <summary>Annual reward payouts of a year (defaults to the current year) with totals.</summary>
    [HttpGet]
    [Authorize(Policy = AppPermissions.ViewRewards)]
    public async Task<ActionResult<RewardPayoutListDto>> GetPayouts([FromQuery] int? year, CancellationToken cancellationToken)
    {
        return Ok(await _rewards.GetPayoutsAsync(year ?? DateTime.Now.Year, cancellationToken));
    }

    [HttpPost("calculate")]
    [Authorize(Policy = AppPermissions.ViewRewards)]
    public async Task<ActionResult<AnnualRewardPayoutDto>> Calculate([FromBody] CalculateRewardRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _rewards.CalculateAsync(request, cancellationToken));
    }

    /// <summary>Calculates payouts for all active employees without one in the given year.</summary>
    [HttpPost("calculate-all")]
    [Authorize(Policy = AppPermissions.ViewRewards)]
    public async Task<ActionResult<object>> CalculateAll([FromBody] CalculateAllRewardsRequest request, CancellationToken cancellationToken)
    {
        var created = await _rewards.CalculateAllForYearAsync(request.Year, cancellationToken);
        return Ok(new { year = request.Year, created });
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = AppPermissions.ApproveRewards)]
    public async Task<ActionResult<AnnualRewardPayoutDto>> Approve(int id, CancellationToken cancellationToken)
    {
        return Ok(await _rewards.ApproveAsync(id, cancellationToken));
    }

    [HttpPost("{id:int}/pay")]
    [Authorize(Policy = AppPermissions.PayRewards)]
    public async Task<ActionResult<RewardPaymentDto>> Pay(int id, [FromBody] PayRewardRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _rewards.PayAsync(id, request, cancellationToken));
    }
}
