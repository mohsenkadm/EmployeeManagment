using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

public class AttendanceRecalculationService : IAttendanceRecalculationService
{
    private readonly AppDbContext _context;

    public AttendanceRecalculationService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AttendanceRecalculationResult> RecalculateAsync(
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var settings = await _context.SystemSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.SettingsId == 1, cancellationToken)
            ?? new SystemSettings();

        var rules = await _context.LateDeductionRules.AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.SortOrder)
            .ToListAsync(cancellationToken);

        var query = _context.Attendances.AsQueryable();
        if (from.HasValue) query = query.Where(a => a.Date >= from.Value.Date);
        if (to.HasValue) query = query.Where(a => a.Date <= to.Value.Date);

        var rows = await query.ToListAsync(cancellationToken);
        var employeeIds = rows.Select(r => r.EmployeeId).Distinct().ToList();
        var employees = await _context.Employees
            .Where(e => employeeIds.Contains(e.EmployeeId))
            .ToDictionaryAsync(e => e.EmployeeId, cancellationToken);

        var result = new AttendanceRecalculationResult();
        foreach (var attendance in rows)
        {
            if (!employees.TryGetValue(attendance.EmployeeId, out var employee))
                continue;

            result.ProcessedCount++;

            var beforeLate = attendance.LateDeductionValue;
            var beforeOt = attendance.OvertimeBonusValue;
            var beforeMinutes = attendance.LateMinutes;
            var beforeExtra = attendance.ExtraHours;
            var beforeStatus = attendance.Status;

            Apply(attendance, employee, settings, rules);

            var changed =
                beforeLate != attendance.LateDeductionValue ||
                beforeOt != attendance.OvertimeBonusValue ||
                beforeMinutes != attendance.LateMinutes ||
                beforeExtra != attendance.ExtraHours ||
                beforeStatus != attendance.Status;

            if (changed) result.UpdatedCount++;

            result.TotalLateDeductions += attendance.LateDeductionValue;
            result.TotalOvertimeBonuses += attendance.OvertimeBonusValue;
        }

        if (result.UpdatedCount > 0)
            await _context.SaveChangesAsync(cancellationToken);

        return result;
    }

    public static void Apply(
        Attendance attendance,
        Employee employee,
        SystemSettings settings,
        IReadOnlyList<LateDeductionRule> rules)
    {
        var calc = AttendanceCalculator.Calculate(
            attendance.Date,
            attendance.CheckInTime,
            attendance.CheckOutTime,
            attendance.IsAbsent,
            settings,
            rules,
            employee.LateDeductionAmount,
            employee.OvertimeHourAmount);

        attendance.LateMinutes = calc.LateMinutes;
        attendance.ExtraHours = calc.ExtraHours;
        attendance.WorkedHours = calc.WorkedHours;
        attendance.LateDeductionValue = calc.LateDeductionValue;
        attendance.OvertimeBonusValue = calc.OvertimeBonusValue;
        attendance.Status = calc.Status;
    }
}
