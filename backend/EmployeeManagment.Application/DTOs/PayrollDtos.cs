using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Application.DTOs;

public class PayrollPreviewItemDto
{
    public bool IsSelected { get; set; } = true;
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public decimal BaseSalary { get; set; }
    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public decimal LateDeductions { get; set; }
    public decimal OvertimeBonuses { get; set; }
    public decimal LoanDeductions { get; set; }
    public decimal NetSalary { get; set; }
    public List<int> InstallmentIds { get; set; } = new();
}

public class PayrollPreviewResultDto
{
    public PayrollPeriodType PeriodType { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public List<PayrollPreviewItemDto> Items { get; set; } = new();
    public decimal TotalNetSalary { get; set; }
}

public class DistributePayrollRequest
{
    public PayrollPeriodType PeriodType { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }

    /// <summary>Null = all employees from the preview. An empty list results in a validation error (as WPF).</summary>
    public List<int>? SelectedEmployeeIds { get; set; }

    public string? Notes { get; set; }
}

public class PayrollRunDto
{
    public int PayrollRunId { get; set; }
    public PayrollPeriodType PeriodType { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? CreatedByAdminId { get; set; }
    public PayrollRunStatus Status { get; set; }
    public string? Notes { get; set; }
    public int ItemsCount { get; set; }
    public decimal TotalNetSalary { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalRemaining { get; set; }
}

public class PayrollItemDto
{
    public int PayrollItemId { get; set; }
    public int PayrollRunId { get; set; }
    public PayrollPeriodType PeriodType { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public decimal BaseSalary { get; set; }
    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public decimal LateDeductions { get; set; }
    public decimal OvertimeBonuses { get; set; }
    public decimal LoanDeductions { get; set; }
    public decimal OtherDeductions { get; set; }
    public decimal OtherAdditions { get; set; }
    public decimal NetSalary { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Remaining { get; set; }
}

public class PayrollItemsResultDto
{
    public List<PayrollItemDto> Items { get; set; } = new();

    /// <summary>Totals over the returned items (WPF PayrollView stat cards).</summary>
    public decimal TotalDistributed { get; set; }

    public decimal TotalPaid { get; set; }
    public decimal TotalRemaining { get; set; }
}

public class PaySalaryRequest
{
    public decimal Amount { get; set; }

    /// <summary>Defaults to today.</summary>
    public DateTime? PaymentDate { get; set; }

    public string? Notes { get; set; }
}

public class SalaryPaymentDto
{
    public int SalaryPaymentId { get; set; }
    public int PayrollItemId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public int? CreatedByAdminId { get; set; }
    public string? Notes { get; set; }
    public decimal ItemPaidAmount { get; set; }
    public decimal ItemRemaining { get; set; }
    public PayrollRunStatus RunStatus { get; set; }
}
