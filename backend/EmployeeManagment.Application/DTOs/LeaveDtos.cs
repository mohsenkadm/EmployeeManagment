using EmployeeManagment.Domain.Entities;

namespace EmployeeManagment.Application.DTOs;

public class LeaveDto
{
    public int LeaveId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public LeaveType LeaveType { get; set; }

    /// <summary>مرضية / سنوية / طارئة / بدون راتب</summary>
    public string LeaveTypeText { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalDays { get; set; }
    public bool IsApproved { get; set; }

    /// <summary>معتمدة / بانتظار الاعتماد</summary>
    public string StatusText { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;
}

public class LeaveStatsDto
{
    public int Total { get; set; }
    public int Approved { get; set; }
    public int Pending { get; set; }
    public int DaysThisMonth { get; set; }
}

public class LeaveListResultDto
{
    public List<LeaveDto> Items { get; set; } = new();

    /// <summary>Stat cards are computed over all leaves (not the filtered list), as in WPF LeavesView.UpdateStats.</summary>
    public LeaveStatsDto Stats { get; set; } = new();
}

public class LeaveQuery
{
    public string? Search { get; set; }
    public LeaveType? LeaveType { get; set; }

    /// <summary>all | approved | pending</summary>
    public string? Status { get; set; }

    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public class SaveLeaveRequest
{
    public int EmployeeId { get; set; }
    public LeaveType LeaveType { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    /// <summary>Optional. Defaults to (EndDate - StartDate) + 1, minimum 1 (WPF LeaveDialog.ResolveTotalDays).</summary>
    public int? TotalDays { get; set; }

    public bool IsApproved { get; set; }
    public string? Reason { get; set; }
}
