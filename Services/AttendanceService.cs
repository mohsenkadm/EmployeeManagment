using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Services;

public class BulkAttendanceResult
{
    public int SuccessCount { get; set; }
    public int SkippedCount { get; set; }
    public List<string> Messages { get; set; } = new();
}

public class AttendanceService
{
    private readonly SettingsService _settingsService = new();
    private readonly PointsService _pointsService = new();

    public async Task ApplyCalculationAsync(Attendance attendance, Employee employee, AppDbContext context)
    {
        var settings = await context.SystemSettings.FirstAsync(s => s.SettingsId == 1);
        var rules = await context.LateDeductionRules.Where(r => r.IsActive).OrderBy(r => r.SortOrder).ToListAsync();

        var result = AttendanceCalculator.Calculate(
            attendance.Date.Date,
            attendance.CheckInTime,
            attendance.CheckOutTime,
            attendance.IsAbsent,
            settings,
            rules,
            employee.LateDeductionAmount,
            employee.OvertimeHourAmount);

        attendance.LateMinutes = result.LateMinutes;
        attendance.ExtraHours = result.ExtraHours;
        attendance.WorkedHours = result.WorkedHours;
        attendance.LateDeductionValue = result.LateDeductionValue;
        attendance.OvertimeBonusValue = result.OvertimeBonusValue;
        attendance.Status = result.Status;
        if (attendance.IsAbsent) attendance.Status = AttendanceStatus.Absent;
    }

    public async Task<BulkAttendanceResult> BulkMarkAsync(IEnumerable<int> employeeIds, DateTime date, bool isAbsent, TimeSpan? checkIn = null, TimeSpan? checkOut = null)
    {
        PermissionService.Require(AppPermission.RecordAttendance);

        var result = new BulkAttendanceResult();
        var ids = employeeIds.Distinct().ToList();
        var day = date.Date;

        using var context = new AppDbContext();
        using var tx = await context.Database.BeginTransactionAsync();

        try
        {
            var settings = await context.SystemSettings.FirstAsync(s => s.SettingsId == 1);
            var employees = await context.Employees.Where(e => ids.Contains(e.EmployeeId) && e.IsActive).ToListAsync();
            var existing = await context.Attendances
                .Where(a => a.Date == day && ids.Contains(a.EmployeeId))
                .Select(a => a.EmployeeId)
                .ToListAsync();

            foreach (var emp in employees)
            {
                if (existing.Contains(emp.EmployeeId))
                {
                    result.SkippedCount++;
                    result.Messages.Add($"{emp.Name}: مسجّل مسبقاً");
                    continue;
                }

                var attendance = new Attendance
                {
                    EmployeeId = emp.EmployeeId,
                    Date = day,
                    IsAbsent = isAbsent,
                    CheckInTime = isAbsent ? null : day + (checkIn ?? settings.WorkStartTime),
                    CheckOutTime = isAbsent ? null : day + (checkOut ?? settings.WorkEndTime),
                    Notes = isAbsent ? "غياب جماعي" : "حضور جماعي"
                };

                await ApplyCalculationAsync(attendance, emp, context);
                context.Attendances.Add(attendance);
                await context.SaveChangesAsync();

                await _pointsService.EnsureAttendancePointAsync(context, emp.EmployeeId, attendance.AttendanceId, day, isAbsent);
                await context.SaveChangesAsync();

                result.SuccessCount++;
            }

            await tx.CommitAsync();
            await AuditService.LogAsync("BulkAttendance", "Attendance", null,
                $"تاريخ {day:yyyy-MM-dd} — نجاح {result.SuccessCount} — تخطي {result.SkippedCount} — غياب={isAbsent}");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }

        return result;
    }

    public async Task<Attendance> SaveAsync(Attendance attendance)
    {
        var isNew = attendance.AttendanceId == 0;
        if (isNew) PermissionService.Require(AppPermission.RecordAttendance);
        else PermissionService.Require(AppPermission.EditAttendance);

        using var context = new AppDbContext();
        using var tx = await context.Database.BeginTransactionAsync();

        try
        {
            var day = attendance.Date.Date;
            attendance.Date = day;

            var duplicate = await context.Attendances.AnyAsync(a =>
                a.EmployeeId == attendance.EmployeeId &&
                a.Date == day &&
                a.AttendanceId != attendance.AttendanceId);

            if (duplicate)
                throw new InvalidOperationException("يوجد سجل حضور لهذا الموظف في نفس اليوم");

            var employee = await context.Employees.FirstAsync(e => e.EmployeeId == attendance.EmployeeId);
            await ApplyCalculationAsync(attendance, employee, context);

            if (isNew)
                context.Attendances.Add(attendance);
            else
                context.Attendances.Update(attendance);

            await context.SaveChangesAsync();
            await _pointsService.EnsureAttendancePointAsync(context, attendance.EmployeeId, attendance.AttendanceId, day, attendance.IsAbsent);
            await context.SaveChangesAsync();
            await tx.CommitAsync();

            await AuditService.LogAsync(isNew ? "Create" : "Update", "Attendance", attendance.AttendanceId,
                $"موظف {attendance.EmployeeId} بتاريخ {day:yyyy-MM-dd}");

            return attendance;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteAsync(int attendanceId)
    {
        PermissionService.Require(AppPermission.DeleteAttendance);
        using var context = new AppDbContext();
        var attendance = await context.Attendances.FindAsync(attendanceId)
            ?? throw new InvalidOperationException("السجل غير موجود");

        var key = $"ATTEND:{attendanceId}";
        var points = await context.PointLedgers.Where(p => p.IdempotencyKey == key).ToListAsync();
        context.PointLedgers.RemoveRange(points);
        context.Attendances.Remove(attendance);
        await context.SaveChangesAsync();
        await AuditService.LogAsync("Delete", "Attendance", attendanceId, null);
    }
}
