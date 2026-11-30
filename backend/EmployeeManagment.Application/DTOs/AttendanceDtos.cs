using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Application.DTOs;

/// <summary>Same values as WPF AttendancePunchMode.</summary>
public enum AttendancePunchMode
{
    CheckIn = 0,
    CheckOut = 1,
    Absent = 2
}

/// <summary>One row of the daily roster (WPF RosterItem).</summary>
public class RosterItemDto
{
    public int EmployeeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsRegistered { get; set; }
    public int? AttendanceId { get; set; }

    /// <summary>غير مسجّل / غائب / بانتظار انصراف / مكتمل (متأخر) / مكتمل</summary>
    public string StatusText { get; set; } = "غير مسجّل";

    /// <summary>none | absent | waiting | late | done</summary>
    public string DayFilterKey { get; set; } = "none";

    public string CheckInText { get; set; } = "—";
    public string CheckOutText { get; set; } = "—";
}

public class DailyRosterDto
{
    public DateTime Date { get; set; }
    public List<RosterItemDto> Items { get; set; } = new();

    // Stat cards (computed before search/status filters, as in WPF LoadRosterAsync)
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public int LateCount { get; set; }

    /// <summary>Attendance rate, rounded (e.g. 85 means 85%).</summary>
    public double AttendanceRatePercent { get; set; }
}

public class AttendanceDto
{
    public int AttendanceId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public decimal ExtraHours { get; set; }
    public int LateMinutes { get; set; }
    public decimal WorkedHours { get; set; }
    public decimal LateDeductionValue { get; set; }
    public decimal OvertimeBonusValue { get; set; }
    public AttendanceStatus Status { get; set; }
    public bool IsAbsent { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// Create/update (WPF AttendanceDialog). Times are time-of-day values; the server combines them with <see cref="Date"/>
/// and recalculates late/overtime through AttendanceCalculator.
/// </summary>
public class SaveAttendanceRequest
{
    public int EmployeeId { get; set; }
    public DateTime Date { get; set; }

    /// <summary>Time of day, e.g. "07:00:00". Ignored when <see cref="IsAbsent"/> is true.</summary>
    public TimeSpan? CheckInTime { get; set; }

    /// <summary>Time of day, e.g. "15:00:00". Ignored when <see cref="IsAbsent"/> is true.</summary>
    public TimeSpan? CheckOutTime { get; set; }

    public bool IsAbsent { get; set; }
    public string? Notes { get; set; }
}

public class AttendanceHistoryQuery
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? Search { get; set; }

    /// <summary>all | present | absent | late</summary>
    public string? Status { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public class BulkPunchRequest
{
    public List<int> EmployeeIds { get; set; } = new();
    public DateTime Date { get; set; }
    public AttendancePunchMode Mode { get; set; }

    /// <summary>Time of day. Defaults to the current server time (as WPF) when omitted. Ignored for Absent.</summary>
    public TimeSpan? PunchTime { get; set; }
}

public class BulkMarkRequest
{
    public List<int> EmployeeIds { get; set; } = new();
    public DateTime Date { get; set; }
    public bool IsAbsent { get; set; }
    public TimeSpan? CheckIn { get; set; }
    public TimeSpan? CheckOut { get; set; }
}

public class BulkAttendanceResultDto
{
    public int SuccessCount { get; set; }
    public int SkippedCount { get; set; }
    public List<string> Messages { get; set; } = new();
}
