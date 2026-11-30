using EmployeeManagment.Application.DTOs;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface IPointsService
{
    /// <summary>
    /// Ensures the automatic daily attendance point (key ATTEND:{attendanceId}); removes it for absences.
    /// Works on the caller's context/unit of work (does not call SaveChanges), as WPF PointsService.
    /// </summary>
    Task EnsureAttendancePointAsync(IAppDbContext context, int employeeId, int attendanceId, DateTime date, bool isAbsent, CancellationToken cancellationToken = default);

    /// <summary>Requires AddPoints or DeductPoints depending on the point type effect.</summary>
    Task<PointLedgerDto> AddManualPointsAsync(AddPointsRequest request, CancellationToken cancellationToken = default);

    Task<PointBalanceDto> GetBalanceAsync(int employeeId, int? year, CancellationToken cancellationToken = default);

    /// <summary>Latest 500 ledger rows of the year (WPF RewardsView.LoadPointsAsync).</summary>
    Task<PointLedgerResultDto> GetLedgerAsync(int year, string? search, CancellationToken cancellationToken = default);

    Task<List<PointTypeDto>> GetPointTypesAsync(CancellationToken cancellationToken = default);

    /// <summary>Idempotent migration of the legacy AnnualRewards table into the ledger. Returns the number of migrated rows.</summary>
    Task<int> MigrateLegacyRewardsAsync(CancellationToken cancellationToken = default);
}
