using System.ComponentModel.DataAnnotations;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Domain.Entities;

public class LoanInstallment
{
    [Key]
    public int InstallmentId { get; set; }

    public int LoanId { get; set; }
    public virtual Loan? Loan { get; set; }

    public int SequenceNumber { get; set; }

    public DateTime DueDate { get; set; }

    public decimal AmountDue { get; set; }

    public decimal AmountPaid { get; set; } = 0;

    public InstallmentStatus Status { get; set; } = InstallmentStatus.Due;

    public virtual ICollection<LoanPayment> Payments { get; set; } = new List<LoanPayment>();

    public decimal Remaining => Math.Max(0, AmountDue - AmountPaid);
}
