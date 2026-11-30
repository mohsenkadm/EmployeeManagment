using System.ComponentModel.DataAnnotations;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Domain.Entities;

public class LoanPayment
{
    [Key]
    public int LoanPaymentId { get; set; }

    public int LoanId { get; set; }
    public virtual Loan? Loan { get; set; }

    public int InstallmentId { get; set; }
    public virtual LoanInstallment? Installment { get; set; }

    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; } = DateTime.Now;

    public LoanPaymentSource Source { get; set; } = LoanPaymentSource.Manual;

    public int? PayrollItemId { get; set; }
    public virtual PayrollItem? PayrollItem { get; set; }

    public int? CreatedByAdminId { get; set; }

    [MaxLength(300)]
    public string? Notes { get; set; }
}
