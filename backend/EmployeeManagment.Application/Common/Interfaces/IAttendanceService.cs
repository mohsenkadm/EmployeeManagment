using EmployeeManagment.Application.DTOs;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface IAttendanceService
{
    /// <summary>Daily roster + stats (WPF AttendanceView.LoadRosterAsync / ApplyRosterFilter).</summary>
    Task<DailyRosterDto> GetDailyRosterAsync(DateTime? date, bool activeOnly, string? search, string? dayStatus, CancellationToken cancellationToken = default);

    /// <summary>Paged history (WPF AttendanceView.LoadAttendanceAsync).</summary>
    Task<PagedResult<AttendanceDto>> GetHistoryAsync(AttendanceHistoryQuery query, CancellationToken cancellationToken = default);

    Task<AttendanceDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Create (RecordAttendance) when id is null, otherwise update (EditAttendance).</summary>
    Task<AttendanceDto> SaveAsync(int? id, SaveAttendanceRequest request, CancellationToken cancellationToken = default);

    /// <summary>Requires DeleteAttendance. Also removes the auto attendance point.</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Requires RecordAttendance.</summary>
    Task<BulkAttendanceResultDto> BulkPunchAsync(BulkPunchRequest request, CancellationToken cancellationToken = default);

    /// <summary>Requires RecordAttendance.</summary>
    Task<BulkAttendanceResultDto> BulkMarkAsync(BulkMarkRequest request, CancellationToken cancellationToken = default);
}
