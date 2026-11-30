using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public class PayrollItem
{
    [Key]
    public int PayrollItemId { get; set; }

    public int PayrollRunId { get; set; }
    public virtual PayrollRun? PayrollRun { get; set; }

    public int EmployeeId { get; set; }
    public virtual Employee? Employee { get; set; }

    public decimal BaseSalary { get; set; }

    public int PresentDays { get; set; }

    public int AbsentDays { get; set; }

    public decimal LateDeductions { get; set; }

    public decimal OvertimeBonuses { get; set; }

    public decimal LoanDeductions { get; set; }

    public decimal OtherDeductions { get; set; }

    public decimal OtherAdditions { get; set; }

    public decimal NetSalary { get; set; }

    public decimal PaidAmount { get; set; } = 0;

    public virtual ICollection<SalaryPayment> Payments { get; set; } = new List<SalaryPayment>();
    public virtual ICollection<LoanPayment> LoanPayments { get; set; } = new List<LoanPayment>();

    public decimal Remaining => Math.Max(0, NetSalary - PaidAmount);
}
