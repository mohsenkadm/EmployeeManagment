using System.ComponentModel.DataAnnotations;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Domain.Entities;

public class Attendance
{
    [Key]
    public int AttendanceId { get; set; }

    public int EmployeeId { get; set; }
    public virtual Employee? Employee { get; set; }

    public DateTime Date { get; set; }

    public DateTime? CheckInTime { get; set; }

    public DateTime? CheckOutTime { get; set; }

    public decimal ExtraHours { get; set; } = 0;

    public int LateMinutes { get; set; } = 0;

    public decimal WorkedHours { get; set; } = 0;

    public decimal LateDeductionValue { get; set; } = 0;

    public decimal OvertimeBonusValue { get; set; } = 0;

    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;

    public bool IsAbsent { get; set; } = false;

    [MaxLength(200)]
    public string? Notes { get; set; }
}
