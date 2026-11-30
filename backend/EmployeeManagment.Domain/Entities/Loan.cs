using System.ComponentModel.DataAnnotations;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Domain.Entities;

/// <summary>
/// Legacy enum kept for migration compatibility. Prefer SalaryType-aligned Weekly/Monthly via LoanScheduleType.
/// </summary>
public enum LoanType
{
    Weekly = 0,
    Installment = 1,
    Monthly = 2
}

public class Loan
{
    [Key]
    public int LoanId { get; set; }

    public int EmployeeId { get; set; }
    public virtual Employee? Employee { get; set; }

    public decimal Amount { get; set; }

    public LoanType LoanType { get; set; } = LoanType.Weekly;

    public int InstallmentCount { get; set; } = 1;

    public decimal InstallmentAmount { get; set; }

    public DateTime FirstDueDate { get; set; } = DateTime.Today;

    /// <summary>Legacy field; kept in sync with InstallmentCount for older UI/reports.</summary>
    public int InstallmentWeeks { get; set; } = 1;

    public decimal PaidAmount { get; set; } = 0;

    public DateTime LoanDate { get; set; } = DateTime.Now;

    public LoanStatus Status { get; set; } = LoanStatus.Active;

    public bool IsFullyPaid { get; set; } = false;

    [MaxLength(200)]
    public string? Notes { get; set; }

    public virtual ICollection<LoanInstallment> Installments { get; set; } = new List<LoanInstallment>();
    public virtual ICollection<LoanPayment> Payments { get; set; } = new List<LoanPayment>();
}
