using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Application.DTOs;

public class LoanDto
{
    public int LoanId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public LoanType LoanType { get; set; }

    /// <summary>أسبوعي / شهري (legacy Installment is shown as monthly, as in WPF)</summary>
    public string LoanTypeText { get; set; } = string.Empty;

    public int InstallmentCount { get; set; }
    public decimal InstallmentAmount { get; set; }
    public DateTime FirstDueDate { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Remaining { get; set; }
    public DateTime LoanDate { get; set; }
    public LoanStatus Status { get; set; }
    public bool IsFullyPaid { get; set; }
    public string? Notes { get; set; }
}

public class LoanDetailDto : LoanDto
{
    public List<InstallmentDto> Installments { get; set; } = new();
    public List<LoanPaymentDto> Payments { get; set; } = new();
}

public class InstallmentDto
{
    public int InstallmentId { get; set; }
    public int LoanId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int SequenceNumber { get; set; }
    public DateTime DueDate { get; set; }
    public decimal AmountDue { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal Remaining { get; set; }

    /// <summary>Overdue is applied for display when unpaid and DueDate &lt; today (WPF LoansView).</summary>
    public InstallmentStatus Status { get; set; }
}

public class LoanPaymentDto
{
    public int LoanPaymentId { get; set; }
    public int LoanId { get; set; }
    public int InstallmentId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public LoanPaymentSource Source { get; set; }
    public int? PayrollItemId { get; set; }
    public string? Notes { get; set; }
}

public class LoanListResultDto
{
    public List<LoanDto> Items { get; set; } = new();

    /// <summary>Sum of Amount of the listed loans (WPF StatLoans).</summary>
    public decimal TotalAmount { get; set; }
}

public class InstallmentQuery
{
    public string? Search { get; set; }

    /// <summary>all | Weekly | Monthly</summary>
    public string? Type { get; set; }

    /// <summary>all or an InstallmentStatus name: Due, PartiallyPaid, Paid, Overdue</summary>
    public string? Status { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public class InstallmentPageDto : PagedResult<InstallmentDto>
{
    /// <summary>Installments with status Due or PartiallyPaid (after overdue adjustment).</summary>
    public int DueCount { get; set; }

    public int OverdueCount { get; set; }
    public decimal RemainingAmount { get; set; }
}

public class CreateLoanRequest
{
    public int EmployeeId { get; set; }
    public decimal Amount { get; set; }

    /// <summary>Weekly (default) or Monthly. Any other value is treated as Weekly (as WPF LoanDialog).</summary>
    public LoanType LoanType { get; set; } = LoanType.Weekly;

    public int InstallmentCount { get; set; } = 1;

    /// <summary>Defaults to today + 7 days.</summary>
    public DateTime? FirstDueDate { get; set; }

    /// <summary>Defaults to today.</summary>
    public DateTime? LoanDate { get; set; }

    public string? Notes { get; set; }
}

/// <summary>WPF LoanDialog edit mode only changes the notes.</summary>
public class UpdateLoanRequest
{
    public string? Notes { get; set; }
}

public class PayInstallmentRequest
{
    public decimal Amount { get; set; }

    /// <summary>Defaults to today.</summary>
    public DateTime? PaymentDate { get; set; }

    public string? Notes { get; set; }
}
