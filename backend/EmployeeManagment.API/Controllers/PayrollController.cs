using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PayrollController : ControllerBase
{
    private readonly IPayrollService _payroll;

    public PayrollController(IPayrollService payroll)
    {
        _payroll = payroll;
    }

    /// <summary>Preview of the payroll for a period (no data is written).</summary>
    [HttpGet("preview")]
    [Authorize(Policy = AppPermissions.ViewPayroll)]
    public async Task<ActionResult<PayrollPreviewResultDto>> Preview(
        [FromQuery] PayrollPeriodType periodType,
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken cancellationToken)
    {
        return Ok(await _payroll.PreviewAsync(periodType, from, to, cancellationToken));
    }

    [HttpPost("distribute")]
    [Authorize(Policy = AppPermissions.DistributePayroll)]
    public async Task<ActionResult<PayrollRunDto>> Distribute([FromBody] DistributePayrollRequest request, CancellationToken cancellationToken)
    {
        var run = await _payroll.DistributeAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetRun), new { id = run.PayrollRunId }, run);
    }

    [HttpGet("runs")]
    [Authorize(Policy = AppPermissions.ViewPayroll)]
    public async Task<ActionResult<List<PayrollRunDto>>> GetRuns(CancellationToken cancellationToken)
    {
        return Ok(await _payroll.GetRunsAsync(cancellationToken));
    }

    [HttpGet("runs/{id:int}")]
    [Authorize(Policy = AppPermissions.ViewPayroll)]
    public async Task<ActionResult<PayrollRunDto>> GetRun(int id, CancellationToken cancellationToken)
    {
        var run = await _payroll.GetRunByIdAsync(id, cancellationToken);
        return run is null ? NotFound(new { message = "دفعة الرواتب غير موجودة." }) : Ok(run);
    }

    /// <summary>Payroll items, newest first (default 200, max 1000). Optionally limited to one run.</summary>
    [HttpGet("items")]
    [Authorize(Policy = AppPermissions.ViewPayroll)]
    public async Task<ActionResult<PayrollItemsResultDto>> GetItems(
        [FromQuery] int? runId,
        [FromQuery] int take = 200,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _payroll.GetItemsAsync(runId, take, cancellationToken));
    }

    [HttpPost("items/{payrollItemId:int}/pay")]
    [Authorize(Policy = AppPermissions.PaySalary)]
    public async Task<ActionResult<SalaryPaymentDto>> PaySalary(int payrollItemId, [FromBody] PaySalaryRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _payroll.PaySalaryAsync(payrollItemId, request, cancellationToken));
    }
}
