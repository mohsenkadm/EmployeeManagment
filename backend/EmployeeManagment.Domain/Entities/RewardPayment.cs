using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public class RewardPayment
{
    [Key]
    public int RewardPaymentId { get; set; }

    public int AnnualRewardPayoutId { get; set; }
    public virtual AnnualRewardPayout? AnnualRewardPayout { get; set; }

    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; } = DateTime.Now;

    public int? CreatedByAdminId { get; set; }

    [MaxLength(300)]
    public string? Notes { get; set; }
}
