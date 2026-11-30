using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public class PointPriceHistory
{
    [Key]
    public int PointPriceHistoryId { get; set; }

    public decimal PricePerPoint { get; set; }

    public DateTime EffectiveFrom { get; set; } = DateTime.Now;

    public int? ChangedByAdminId { get; set; }

    [MaxLength(200)]
    public string? Notes { get; set; }
}
