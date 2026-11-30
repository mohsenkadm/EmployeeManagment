using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public enum PointType
{
    Attendance,
    WorkAppreciation,
    PrayerAndFasting,
    EthicalBehavior
}

public class AnnualReward
{
    [Key]
    public int RewardId { get; set; }

    public int EmployeeId { get; set; }
    public virtual Employee? Employee { get; set; }

    public int Year { get; set; }

    public PointType PointType { get; set; }

    public int Points { get; set; }

    public DateTime RecordedDate { get; set; } = DateTime.Now;

    [MaxLength(200)]
    public string? Notes { get; set; }
}
