using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public enum LeaveType
{
    Sick,
    Annual,
    Emergency,
    Unpaid
}

public class Leave
{
    [Key]
    public int LeaveId { get; set; }

    public int EmployeeId { get; set; }
    public virtual Employee? Employee { get; set; }

    public LeaveType LeaveType { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public int TotalDays { get; set; }

    public bool IsApproved { get; set; } = false;

    [MaxLength(500)]
    public string? Reason { get; set; }
}
