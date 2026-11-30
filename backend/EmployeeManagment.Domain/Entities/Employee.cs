using System.ComponentModel.DataAnnotations;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Domain.Entities;

public class Employee
{
    [Key]
    public int EmployeeId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    public decimal Salary { get; set; }

    public SalaryType SalaryType { get; set; } = SalaryType.Weekly;

    public decimal LateDeductionAmount { get; set; } = 5000m;

    public decimal OvertimeHourAmount { get; set; } = 5000m;

    [MaxLength(200)]
    public string WorkAddress { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.Now;

    public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
    public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();
    public virtual ICollection<Leave> Leaves { get; set; } = new List<Leave>();
    public virtual ICollection<AnnualReward> AnnualRewards { get; set; } = new List<AnnualReward>();
    public virtual ICollection<PointLedger> PointLedgers { get; set; } = new List<PointLedger>();
    public virtual ICollection<PayrollItem> PayrollItems { get; set; } = new List<PayrollItem>();
    public virtual ICollection<AnnualRewardPayout> AnnualRewardPayouts { get; set; } = new List<AnnualRewardPayout>();
}
