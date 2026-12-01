using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendance;
    private readonly IAttendanceRecalculationService _recalculation;

    public AttendanceController(IAttendanceService attendance, IAttendanceRecalculationService recalculation)
    {
        _attendance = attendance;
        _recalculation = recalculation;
    }

    /// <summary>Daily roster for a date with present/absent/late stats.</summary>
    /// <param name="status">all | none | absent | waiting | done | late</param>
    [HttpGet("roster")]
    [Authorize(Policy = AppPermissions.ViewAttendance)]
    public async Task<ActionResult<DailyRosterDto>> GetRoster(
        [FromQuery] DateTime? date,
        [FromQuery] bool activeOnly = true,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _attendance.GetDailyRosterAsync(date, activeOnly, search, status, cancellationToken));
    }

    /// <summary>Paged attendance history.</summary>
    [HttpGet]
    [Authorize(Policy = AppPermissions.ViewAttendance)]
    public async Task<ActionResult<PagedResult<AttendanceDto>>> GetHistory(
        [FromQuery] AttendanceHistoryQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await _attendance.GetHistoryAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = AppPermissions.ViewAttendance)]
    public async Task<ActionResult<AttendanceDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await _attendance.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound(new { message = "السجل غير موجود" }) : Ok(item);
    }

    [HttpPost]
    [Authorize(Policy = AppPermissions.RecordAttendance)]
    public async Task<ActionResult<AttendanceDto>> Create([FromBody] SaveAttendanceRequest request, CancellationToken cancellationToken)
    {
        var created = await _attendance.SaveAsync(null, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.AttendanceId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPermissions.EditAttendance)]
    public async Task<ActionResult<AttendanceDto>> Update(int id, [FromBody] SaveAttendanceRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _attendance.SaveAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPermissions.DeleteAttendance)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _attendance.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Quick punch (check-in / check-out / absent) for several employees.</summary>
    [HttpPost("bulk-punch")]
    [Authorize(Policy = AppPermissions.RecordAttendance)]
    public async Task<ActionResult<BulkAttendanceResultDto>> BulkPunch([FromBody] BulkPunchRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _attendance.BulkPunchAsync(request, cancellationToken));
    }

    /// <summary>Bulk mark present (default shift times) or absent for several employees.</summary>
    [HttpPost("bulk-mark")]
    [Authorize(Policy = AppPermissions.RecordAttendance)]
    public async Task<ActionResult<BulkAttendanceResultDto>> BulkMark([FromBody] BulkMarkRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _attendance.BulkMarkAsync(request, cancellationToken));
    }

    /// <summary>
    /// Recompute late deductions and overtime bonuses for attendance rows
    /// using current settings and late-tier rules (real IQD amounts).
    /// </summary>
    [HttpPost("recalculate")]
    [Authorize(Policy = AppPermissions.EditAttendance)]
    public async Task<ActionResult<AttendanceRecalculationResult>> Recalculate(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        return Ok(await _recalculation.RecalculateAsync(from, to, cancellationToken));
    }
}
