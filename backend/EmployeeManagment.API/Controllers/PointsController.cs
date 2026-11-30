using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PointsController : ControllerBase
{
    private readonly IPointsService _points;

    public PointsController(IPointsService points)
    {
        _points = points;
    }

    /// <summary>Latest 500 ledger rows of a year (defaults to the current year).</summary>
    [HttpGet]
    [Authorize(Policy = AppPermissions.ViewPoints)]
    public async Task<ActionResult<PointLedgerResultDto>> GetLedger([FromQuery] int? year, [FromQuery] string? search, CancellationToken cancellationToken)
    {
        return Ok(await _points.GetLedgerAsync(year ?? DateTime.Now.Year, search, cancellationToken));
    }

    [HttpGet("types")]
    [Authorize(Policy = AppPermissions.ViewPoints)]
    public async Task<ActionResult<List<PointTypeDto>>> GetTypes(CancellationToken cancellationToken)
    {
        return Ok(await _points.GetPointTypesAsync(cancellationToken));
    }

    [HttpGet("balance/{employeeId:int}")]
    [Authorize(Policy = AppPermissions.ViewPoints)]
    public async Task<ActionResult<PointBalanceDto>> GetBalance(int employeeId, [FromQuery] int? year, CancellationToken cancellationToken)
    {
        return Ok(await _points.GetBalanceAsync(employeeId, year, cancellationToken));
    }

    /// <summary>
    /// Adds a manual point entry. AddPoints or DeductPoints is enforced by the service depending on the point type effect
    /// (both imply the rewards screen access checked here).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AppPermissions.ViewPoints)]
    public async Task<ActionResult<PointLedgerDto>> Add([FromBody] AddPointsRequest request, CancellationToken cancellationToken)
    {
        var created = await _points.AddManualPointsAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Idempotent migration of the legacy AnnualRewards table into the ledger (WPF runs it at startup).</summary>
    [HttpPost("migrate-legacy")]
    [Authorize(Policy = AppPermissions.ManageSettings)]
    public async Task<ActionResult<object>> MigrateLegacy(CancellationToken cancellationToken)
    {
        var migrated = await _points.MigrateLegacyRewardsAsync(cancellationToken);
        return Ok(new { migrated });
    }
}
