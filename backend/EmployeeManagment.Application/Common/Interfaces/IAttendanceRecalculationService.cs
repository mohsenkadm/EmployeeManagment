namespace EmployeeManagment.Application.Common.Interfaces;

public interface IAttendanceRecalculationService
{
    /// <summary>
    /// Recomputes late minutes/deduction and overtime on attendance rows
    /// using current system settings, late rules, and employee rates.
    /// </summary>
    Task<AttendanceRecalculationResult> RecalculateAsync(
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default);
}

public class AttendanceRecalculationResult
{
    public int ProcessedCount { get; set; }
    public int UpdatedCount { get; set; }
    public decimal TotalLateDeductions { get; set; }
    public decimal TotalOvertimeBonuses { get; set; }
}
