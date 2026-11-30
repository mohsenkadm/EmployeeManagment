using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public class SalaryPayment
{
    [Key]
    public int SalaryPaymentId { get; set; }

    public int PayrollItemId { get; set; }
    public virtual PayrollItem? PayrollItem { get; set; }

    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; } = DateTime.Now;

    public int? CreatedByAdminId { get; set; }

    [MaxLength(300)]
    public string? Notes { get; set; }
}
