using System.ComponentModel.DataAnnotations;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Domain.Entities;

public class AnnualRewardPayout
{
    [Key]
    public int AnnualRewardPayoutId { get; set; }

    public int EmployeeId { get; set; }
    public virtual Employee? Employee { get; set; }

    public int Year { get; set; }

    public int PointsUsed { get; set; }

    public decimal PointPriceSnapshot { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal PaidAmount { get; set; } = 0;

    public RewardPayoutStatus Status { get; set; } = RewardPayoutStatus.Calculated;

    public DateTime CalculatedAt { get; set; } = DateTime.Now;

    public DateTime? ApprovedAt { get; set; }

    public int? CalculatedByAdminId { get; set; }

    public int? ApprovedByAdminId { get; set; }

    public virtual ICollection<RewardPayment> Payments { get; set; } = new List<RewardPayment>();

    public decimal Remaining => Math.Max(0, TotalAmount - PaidAmount);
}
