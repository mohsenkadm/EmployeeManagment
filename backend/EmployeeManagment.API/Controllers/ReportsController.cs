using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    /// <summary>The 15 available report keys.</summary>
    [HttpGet]
    [Authorize(Policy = AppPermissions.ViewReports)]
    public ActionResult<IReadOnlyList<ReportDefinitionDto>> GetDefinitions()
    {
        return Ok(_reports.GetDefinitions());
    }

    /// <param name="key">employees_all, employees_salaries, employees_payroll, att_full, att_absent, att_overtime, att_late, loans_all, loans_unpaid, loans_overdue, leaves_all, rewards_annual, rewards_by_type, rewards_ledger, rewards_payouts</param>
    [HttpGet("{key}")]
    [Authorize(Policy = AppPermissions.ViewReports)]
    public async Task<ActionResult<ReportResultDto>> Get(string key, [FromQuery] ReportQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _reports.GetReportAsync(key, query, cancellationToken));
    }

    /// <summary>Downloads the report as an .xlsx file (same filters as the report endpoint).</summary>
    [HttpGet("{key}/export")]
    [Authorize(Policy = AppPermissions.ExportReports)]
    public async Task<IActionResult> Export(string key, [FromQuery] ReportQuery query, CancellationToken cancellationToken)
    {
        var file = await _reports.ExportAsync(key, query, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
