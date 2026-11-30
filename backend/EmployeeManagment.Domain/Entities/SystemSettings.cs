using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public class SystemSettings
{
    [Key]
    public int SettingsId { get; set; } = 1;

    public TimeSpan WorkStartTime { get; set; } = new TimeSpan(7, 0, 0);

    public TimeSpan WorkEndTime { get; set; } = new TimeSpan(15, 0, 0);

    public int LateGraceMinutes { get; set; } = 15;

    public decimal DefaultLateDeductionAmount { get; set; } = 5000m;

    public decimal DefaultOvertimeHourAmount { get; set; } = 5000m;

    /// <summary>Minutes after end time before first overtime bonus applies.</summary>
    public int OvertimeGraceMinutes { get; set; } = 40;

    public decimal PointPrice { get; set; } = 1000m;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
