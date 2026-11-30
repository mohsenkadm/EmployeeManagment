using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _settings;

    public SettingsController(ISettingsService settings)
    {
        _settings = settings;
    }

    /// <summary>Readable by any authenticated admin (WPF SettingsService.GetAsync has no permission check).</summary>
    [HttpGet]
    public async Task<ActionResult<SystemSettingsDto>> Get(CancellationToken cancellationToken)
    {
        return Ok(await _settings.GetAsync(cancellationToken));
    }

    [HttpPut]
    [Authorize(Policy = AppPermissions.ManageSettings)]
    public async Task<ActionResult<SystemSettingsDto>> Save([FromBody] SaveSettingsRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _settings.SaveSettingsAsync(request, cancellationToken));
    }

    [HttpGet("late-rules")]
    public async Task<ActionResult<List<LateDeductionRuleDto>>> GetLateRules(CancellationToken cancellationToken)
    {
        return Ok(await _settings.GetLateRulesAsync(cancellationToken));
    }

    /// <summary>Replaces all late-deduction rules.</summary>
    [HttpPut("late-rules")]
    [Authorize(Policy = AppPermissions.ManageSettings)]
    public async Task<ActionResult<List<LateDeductionRuleDto>>> SaveLateRules([FromBody] SaveLateRulesRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _settings.SaveLateRulesAsync(request, cancellationToken));
    }
}
