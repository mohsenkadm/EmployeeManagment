using System.ComponentModel.DataAnnotations;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Domain.Entities;

public class PayrollRun
{
    [Key]
    public int PayrollRunId { get; set; }

    public PayrollPeriodType PeriodType { get; set; }

    public DateTime PeriodStart { get; set; }

    public DateTime PeriodEnd { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public int? CreatedByAdminId { get; set; }

    public PayrollRunStatus Status { get; set; } = PayrollRunStatus.Distributed;

    [MaxLength(300)]
    public string? Notes { get; set; }

    public virtual ICollection<PayrollItem> Items { get; set; } = new List<PayrollItem>();
}
