using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employees;

    public EmployeesController(IEmployeeService employees)
    {
        _employees = employees;
    }

    [HttpGet]
    [Authorize(Policy = AppPermissions.ViewEmployees)]
    public async Task<ActionResult<PagedResult<EmployeeDto>>> GetPaged(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var result = await _employees.GetPagedAsync(search, isActive, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = AppPermissions.ViewEmployees)]
    public async Task<ActionResult<EmployeeDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var employee = await _employees.GetByIdAsync(id, cancellationToken);
        return employee is null ? NotFound(new { message = "الموظف غير موجود." }) : Ok(employee);
    }

    [HttpPost]
    [Authorize(Policy = AppPermissions.AddEmployee)]
    public async Task<ActionResult<EmployeeDto>> Create([FromBody] SaveEmployeeRequest request, CancellationToken cancellationToken)
    {
        var created = await _employees.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.EmployeeId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPermissions.EditEmployee)]
    public async Task<ActionResult<EmployeeDto>> Update(int id, [FromBody] SaveEmployeeRequest request, CancellationToken cancellationToken)
    {
        var updated = await _employees.UpdateAsync(id, request, cancellationToken);
        return updated is null ? NotFound(new { message = "الموظف غير موجود." }) : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPermissions.DeleteEmployee)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _employees.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound(new { message = "الموظف غير موجود." });
    }
}
