using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LoansController : ControllerBase
{
    private readonly ILoanService _loans;

    public LoansController(ILoanService loans)
    {
        _loans = loans;
    }

    /// <param name="type">all | Weekly | Monthly</param>
    [HttpGet]
    [Authorize(Policy = AppPermissions.ViewLoans)]
    public async Task<ActionResult<LoanListResultDto>> GetLoans([FromQuery] string? search, [FromQuery] string? type, CancellationToken cancellationToken)
    {
        return Ok(await _loans.GetLoansAsync(search, type, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = AppPermissions.ViewLoans)]
    public async Task<ActionResult<LoanDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var loan = await _loans.GetByIdAsync(id, cancellationToken);
        return loan is null ? NotFound(new { message = "القرض غير موجود." }) : Ok(loan);
    }

    /// <summary>Paged installments with due/overdue/remaining stats.</summary>
    [HttpGet("installments")]
    [Authorize(Policy = AppPermissions.ViewLoans)]
    public async Task<ActionResult<InstallmentPageDto>> GetInstallments([FromQuery] InstallmentQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _loans.GetInstallmentsAsync(query, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = AppPermissions.AddLoan)]
    public async Task<ActionResult<LoanDto>> Create([FromBody] CreateLoanRequest request, CancellationToken cancellationToken)
    {
        var created = await _loans.CreateLoanAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.LoanId }, created);
    }

    /// <summary>Only the notes of an existing loan can be edited (as WPF).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPermissions.AddLoan)]
    public async Task<ActionResult<LoanDto>> UpdateNotes(int id, [FromBody] UpdateLoanRequest request, CancellationToken cancellationToken)
    {
        var updated = await _loans.UpdateNotesAsync(id, request, cancellationToken);
        return updated is null ? NotFound(new { message = "القرض غير موجود." }) : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPermissions.AddLoan)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _loans.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound(new { message = "القرض غير موجود." });
    }

    [HttpPost("installments/{installmentId:int}/pay")]
    [Authorize(Policy = AppPermissions.PayInstallment)]
    public async Task<ActionResult<LoanPaymentDto>> PayInstallment(int installmentId, [FromBody] PayInstallmentRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _loans.PayInstallmentAsync(installmentId, request, cancellationToken));
    }
}
