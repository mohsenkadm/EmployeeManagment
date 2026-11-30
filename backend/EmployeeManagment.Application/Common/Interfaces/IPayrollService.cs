using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface IPayrollService
{
    /// <summary>Requires ViewPayroll.</summary>
    Task<PayrollPreviewResultDto> PreviewAsync(PayrollPeriodType periodType, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default);

    /// <summary>Requires DistributePayroll. Creates run + items and deducts loan installments in one transaction.</summary>
    Task<PayrollRunDto> DistributeAsync(DistributePayrollRequest request, CancellationToken cancellationToken = default);

    /// <summary>Requires PaySalary.</summary>
    Task<SalaryPaymentDto> PaySalaryAsync(int payrollItemId, PaySalaryRequest request, CancellationToken cancellationToken = default);

    /// <summary>Latest items (WPF: newest first, max 200 by default).</summary>
    Task<PayrollItemsResultDto> GetItemsAsync(int? runId, int take, CancellationToken cancellationToken = default);

    Task<List<PayrollRunDto>> GetRunsAsync(CancellationToken cancellationToken = default);
    Task<PayrollRunDto?> GetRunByIdAsync(int id, CancellationToken cancellationToken = default);
}
