using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPermissions.ManageAdmins)]
public class AdminsController : ControllerBase
{
    private readonly IAdminService _admins;

    public AdminsController(IAdminService admins)
    {
        _admins = admins;
    }

    [HttpGet]
    public async Task<ActionResult<List<AdminDto>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _admins.GetAllAsync(cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdminDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var admin = await _admins.GetByIdAsync(id, cancellationToken);
        return admin is null ? NotFound(new { message = "المدير غير موجود." }) : Ok(admin);
    }

    [HttpPost]
    public async Task<ActionResult<AdminDto>> Create([FromBody] CreateAdminRequest request, CancellationToken cancellationToken)
    {
        var created = await _admins.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.AdminId }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AdminDto>> Update(int id, [FromBody] UpdateAdminRequest request, CancellationToken cancellationToken)
    {
        var updated = await _admins.UpdateAsync(id, request, cancellationToken);
        return updated is null ? NotFound(new { message = "المدير غير موجود." }) : Ok(updated);
    }

    /// <summary>The main admin (AdminId = 1) cannot be deleted.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _admins.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound(new { message = "المدير غير موجود." });
    }
}
