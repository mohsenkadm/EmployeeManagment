using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeavesController : ControllerBase
{
    private readonly ILeaveService _leaves;

    public LeavesController(ILeaveService leaves)
    {
        _leaves = leaves;
    }

    [HttpGet]
    [Authorize(Policy = AppPermissions.ViewLeaves)]
    public async Task<ActionResult<LeaveListResultDto>> Get([FromQuery] LeaveQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _leaves.GetAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = AppPermissions.ViewLeaves)]
    public async Task<ActionResult<LeaveDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var leave = await _leaves.GetByIdAsync(id, cancellationToken);
        return leave is null ? NotFound(new { message = "الإجازة غير موجودة." }) : Ok(leave);
    }

    [HttpPost]
    [Authorize(Policy = AppPermissions.ManageLeaves)]
    public async Task<ActionResult<LeaveDto>> Create([FromBody] SaveLeaveRequest request, CancellationToken cancellationToken)
    {
        var created = await _leaves.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.LeaveId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPermissions.ManageLeaves)]
    public async Task<ActionResult<LeaveDto>> Update(int id, [FromBody] SaveLeaveRequest request, CancellationToken cancellationToken)
    {
        var updated = await _leaves.UpdateAsync(id, request, cancellationToken);
        return updated is null ? NotFound(new { message = "الإجازة غير موجودة." }) : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPermissions.ManageLeaves)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _leaves.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound(new { message = "الإجازة غير موجودة." });
    }
}
