using System.Linq.Expressions;
using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>
/// Port of WPF AttendanceService + AttendanceView/AttendanceDialog/AttendanceQuickDialog business logic.
/// Calculations are delegated to <see cref="AttendanceCalculator"/> unchanged.
/// </summary>
public class AttendanceService : IAttendanceService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly IPointsService _points;

    public AttendanceService(AppDbContext context, ICurrentUserService currentUser, IAuditService audit, IPointsService points)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
        _points = points;
    }

    private static readonly Expression<Func<Attendance, AttendanceDto>> ToDtoExpression = a => new AttendanceDto
    {
        AttendanceId = a.AttendanceId,
        EmployeeId = a.EmployeeId,
        EmployeeName = a.Employee != null ? a.Employee.Name : string.Empty,
        Date = a.Date,
        CheckInTime = a.CheckInTime,
        CheckOutTime = a.CheckOutTime,
        ExtraHours = a.ExtraHours,
        LateMinutes = a.LateMinutes,
        WorkedHours = a.WorkedHours,
        LateDeductionValue = a.LateDeductionValue,
        OvertimeBonusValue = a.OvertimeBonusValue,
        Status = a.Status,
        IsAbsent = a.IsAbsent,
        Notes = a.Notes
    };

    // ---------------------------------------------------------------- queries

    public async Task<DailyRosterDto> GetDailyRosterAsync(DateTime? date, bool activeOnly, string? search, string? dayStatus, CancellationToken cancellationToken = default)
    {
        var day = date?.Date ?? DateTime.Today;

        var employeesQuery = _context.Employees.AsNoTracking().AsQueryable();
        if (activeOnly) employeesQuery = employeesQuery.Where(e => e.IsActive);

        var employees = await employeesQuery.OrderBy(e => e.Name).ToListAsync(cancellationToken);
        var registered = await _context.Attendances.AsNoTracking().Where(a => a.Date == day).ToListAsync(cancellationToken);

        var all = employees.Select(e =>
        {
            var att = registered.FirstOrDefault(a => a.EmployeeId == e.EmployeeId);
            string status;
            string key;
            if (att == null)
            {
                status = "غير مسجّل";
                key = "none";
            }
            else if (att.IsAbsent)
            {
                status = "غائب";
                key = "absent";
            }
            else if (att.CheckOutTime == null)
            {
                status = "بانتظار انصراف";
                key = "waiting";
            }
            else if (att.LateMinutes > 0)
            {
                status = "مكتمل (متأخر)";
                key = "late";
            }
            else
            {
                status = "مكتمل";
                key = "done";
            }

            return new RosterItemDto
            {
                EmployeeId = e.EmployeeId,
                Name = e.Name,
                IsActive = e.IsActive,
                IsRegistered = att != null,
                AttendanceId = att?.AttendanceId,
                StatusText = status,
                DayFilterKey = key,
                CheckInText = att?.CheckInTime?.ToString("HH:mm") ?? "—",
                CheckOutText = att?.CheckOutTime?.ToString("HH:mm") ?? "—"
            };
        }).ToList();

        // Stats (before filters), same as WPF LoadRosterAsync
        var present = registered.Count(a => !a.IsAbsent);
        var absent = registered.Count(a => a.IsAbsent);
        var late = registered.Count(a => !a.IsAbsent && a.LateMinutes > 0);
        var denom = employees.Count(e => e.IsActive);
        if (denom == 0) denom = employees.Count;

        // Filters (WPF ApplyRosterFilter)
        IEnumerable<RosterItemDto> query = all;
        search = search?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(r => r.Name.Contains(search, StringComparison.OrdinalIgnoreCase));

        var statusTag = string.IsNullOrWhiteSpace(dayStatus) ? "all" : dayStatus.Trim();
        if (statusTag != "all")
        {
            query = statusTag == "late"
                ? query.Where(r => r.DayFilterKey is "late")
                : query.Where(r => r.DayFilterKey == statusTag || (statusTag == "done" && r.DayFilterKey == "late"));
        }

        return new DailyRosterDto
        {
            Date = day,
            Items = query.ToList(),
            PresentCount = present,
            AbsentCount = absent,
            LateCount = late,
            AttendanceRatePercent = denom == 0 ? 0 : Math.Round(present * 100.0 / denom)
        };
    }

    public async Task<PagedResult<AttendanceDto>> GetHistoryAsync(AttendanceHistoryQuery request, CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 25 : request.PageSize;

        var query = _context.Attendances.AsNoTracking().AsQueryable();

        if (request.From.HasValue)
        {
            var from = request.From.Value.Date;
            query = query.Where(a => a.Date >= from);
        }

        if (request.To.HasValue)
        {
            var to = request.To.Value.Date;
            query = query.Where(a => a.Date <= to);
        }

        var search = request.Search?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(a => a.Employee!.Name.Contains(search));

        query = (request.Status ?? "all") switch
        {
            "present" => query.Where(a => !a.IsAbsent && a.LateMinutes == 0),
            "absent" => query.Where(a => a.IsAbsent),
            "late" => query.Where(a => !a.IsAbsent && a.LateMinutes > 0),
            _ => query
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.Date)
            .ThenByDescending(a => a.AttendanceId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToDtoExpression)
            .ToListAsync(cancellationToken);

        return new PagedResult<AttendanceDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<AttendanceDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Attendances.AsNoTracking()
            .Where(a => a.AttendanceId == id)
            .Select(ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // ---------------------------------------------------------------- calculation

    private async Task<(SystemSettings settings, List<LateDeductionRule> rules)> LoadCalculationContextAsync(CancellationToken cancellationToken)
    {
        var settings = await _context.SystemSettings.AsNoTracking()
                           .FirstOrDefaultAsync(s => s.SettingsId == 1, cancellationToken)
                       ?? new SystemSettings();
        var rules = await _context.LateDeductionRules.AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.SortOrder)
            .ToListAsync(cancellationToken);
        return (settings, rules);
    }

    /// <summary>WPF AttendanceService.ApplyCalculationAsync.</summary>
    private static void ApplyCalculation(Attendance attendance, Employee employee, SystemSettings settings, IReadOnlyList<LateDeductionRule> rules)
    {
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

    // ---------------------------------------------------------------- save / delete

    public async Task<AttendanceDto> SaveAsync(int? id, SaveAttendanceRequest request, CancellationToken cancellationToken = default)
    {
        var isNew = id == null;
        if (isNew) await _currentUser.RequirePermissionAsync(AppPermission.RecordAttendance, cancellationToken);
        else await _currentUser.RequirePermissionAsync(AppPermission.EditAttendance, cancellationToken);

        // AttendanceDialog.ValidateInputs
        if (request.EmployeeId <= 0)
            throw new ValidationException("الرجاء اختيار الموظف");
        if (request.Date == default)
            throw new ValidationException("الرجاء اختيار التاريخ");
        var notes = request.Notes?.Trim() ?? string.Empty;
        if (notes.Length > 200)
            throw new ValidationException("الملاحظات يجب ألا تتجاوز 200 حرف");

        var day = request.Date.Date;

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            Attendance attendance;
            if (isNew)
            {
                attendance = new Attendance();
            }
            else
            {
                attendance = await _context.Attendances.FirstOrDefaultAsync(a => a.AttendanceId == id!.Value, cancellationToken)
                             ?? throw new KeyNotFoundException("السجل غير موجود");
            }

            attendance.EmployeeId = request.EmployeeId;
            attendance.Date = day;
            attendance.IsAbsent = request.IsAbsent;
            attendance.Notes = notes;

            if (!attendance.IsAbsent)
            {
                attendance.CheckInTime = request.CheckInTime.HasValue ? day.Add(request.CheckInTime.Value) : null;
                attendance.CheckOutTime = request.CheckOutTime.HasValue ? day.Add(request.CheckOutTime.Value) : null;
            }
            else
            {
                attendance.CheckInTime = null;
                attendance.CheckOutTime = null;
            }

            var attendanceId = attendance.AttendanceId;
            var duplicate = await _context.Attendances.AnyAsync(a =>
                a.EmployeeId == attendance.EmployeeId &&
                a.Date == day &&
                a.AttendanceId != attendanceId, cancellationToken);

            if (duplicate)
                throw new ValidationException("يوجد سجل حضور لهذا الموظف في نفس اليوم");

            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeId == attendance.EmployeeId, cancellationToken)
                           ?? throw new KeyNotFoundException("الموظف غير موجود.");

            var (settings, rules) = await LoadCalculationContextAsync(cancellationToken);
            ApplyCalculation(attendance, employee, settings, rules);

            if (isNew)
                _context.Attendances.Add(attendance);

            await _context.SaveChangesAsync(cancellationToken);
            await _points.EnsureAttendancePointAsync(_context, attendance.EmployeeId, attendance.AttendanceId, day, attendance.IsAbsent, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _audit.LogAsync(isNew ? "Create" : "Update", "Attendance", attendance.AttendanceId,
                $"موظف {attendance.EmployeeId} بتاريخ {day:yyyy-MM-dd}");

            return ToDto(attendance, employee.Name);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.DeleteAttendance, cancellationToken);

        var attendance = await _context.Attendances.FindAsync(new object[] { id }, cancellationToken)
                         ?? throw new KeyNotFoundException("السجل غير موجود");

        var key = $"ATTEND:{id}";
        var points = await _context.PointLedgers.Where(p => p.IdempotencyKey == key).ToListAsync(cancellationToken);
        _context.PointLedgers.RemoveRange(points);
        _context.Attendances.Remove(attendance);
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("Delete", "Attendance", id, null);
    }

    // ---------------------------------------------------------------- bulk

    public async Task<BulkAttendanceResultDto> BulkMarkAsync(BulkMarkRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.RecordAttendance, cancellationToken);

        var result = new BulkAttendanceResultDto();
        var ids = (request.EmployeeIds ?? new List<int>()).Distinct().ToList();
        var day = request.Date.Date;
        var isAbsent = request.IsAbsent;

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var (settings, rules) = await LoadCalculationContextAsync(cancellationToken);
            var employees = await _context.Employees.Where(e => ids.Contains(e.EmployeeId) && e.IsActive).ToListAsync(cancellationToken);
            var existing = await _context.Attendances
                .Where(a => a.Date == day && ids.Contains(a.EmployeeId))
                .Select(a => a.EmployeeId)
                .ToListAsync(cancellationToken);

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
                    CheckInTime = isAbsent ? null : day + (request.CheckIn ?? settings.WorkStartTime),
                    CheckOutTime = isAbsent ? null : day + (request.CheckOut ?? settings.WorkEndTime),
                    Notes = isAbsent ? "غياب جماعي" : "حضور جماعي"
                };

                ApplyCalculation(attendance, emp, settings, rules);
                _context.Attendances.Add(attendance);
                await _context.SaveChangesAsync(cancellationToken);

                await _points.EnsureAttendancePointAsync(_context, emp.EmployeeId, attendance.AttendanceId, day, isAbsent, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                result.SuccessCount++;
            }

            await tx.CommitAsync(cancellationToken);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }

        await _audit.LogAsync("BulkAttendance", "Attendance", null,
            $"تاريخ {day:yyyy-MM-dd} — نجاح {result.SuccessCount} — تخطي {result.SkippedCount} — غياب={isAbsent}");

        return result;
    }

    public async Task<BulkAttendanceResultDto> BulkPunchAsync(BulkPunchRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.RecordAttendance, cancellationToken);

        var result = new BulkAttendanceResultDto();
        var ids = (request.EmployeeIds ?? new List<int>()).Distinct().ToList();
        if (ids.Count == 0) return result;

        var mode = request.Mode;
        var day = request.Date.Date;
        var time = request.PunchTime ?? DateTime.Now.TimeOfDay;

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var (settings, rules) = await LoadCalculationContextAsync(cancellationToken);
            var employees = await _context.Employees
                .Where(e => ids.Contains(e.EmployeeId) && e.IsActive)
                .ToListAsync(cancellationToken);
            var existingMap = await _context.Attendances
                .Where(a => a.Date == day && ids.Contains(a.EmployeeId))
                .ToDictionaryAsync(a => a.EmployeeId, cancellationToken);

            foreach (var emp in employees)
            {
                existingMap.TryGetValue(emp.EmployeeId, out var existing);

                switch (mode)
                {
                    case AttendancePunchMode.CheckIn:
                    {
                        if (existing != null)
                        {
                            if (existing.IsAbsent)
                            {
                                result.SkippedCount++;
                                result.Messages.Add($"{emp.Name}: مسجّل كغائب");
                                continue;
                            }

                            existing.CheckInTime = day + time;
                            existing.IsAbsent = false;
                            existing.Notes = string.IsNullOrWhiteSpace(existing.Notes)
                                ? "تحديث حضور"
                                : existing.Notes;
                            ApplyCalculation(existing, emp, settings, rules);
                            await _context.SaveChangesAsync(cancellationToken);
                            await _points.EnsureAttendancePointAsync(_context, emp.EmployeeId, existing.AttendanceId, day, false, cancellationToken);
                            await _context.SaveChangesAsync(cancellationToken);
                            result.SuccessCount++;
                            break;
                        }

                        var created = new Attendance
                        {
                            EmployeeId = emp.EmployeeId,
                            Date = day,
                            IsAbsent = false,
                            CheckInTime = day + time,
                            CheckOutTime = null,
                            Notes = "حضور سريع"
                        };
                        ApplyCalculation(created, emp, settings, rules);
                        _context.Attendances.Add(created);
                        await _context.SaveChangesAsync(cancellationToken);
                        await _points.EnsureAttendancePointAsync(_context, emp.EmployeeId, created.AttendanceId, day, false, cancellationToken);
                        await _context.SaveChangesAsync(cancellationToken);
                        result.SuccessCount++;
                        break;
                    }

                    case AttendancePunchMode.CheckOut:
                    {
                        if (existing != null)
                        {
                            if (existing.IsAbsent)
                            {
                                result.SkippedCount++;
                                result.Messages.Add($"{emp.Name}: مسجّل كغائب");
                                continue;
                            }

                            if (existing.CheckInTime.HasValue &&
                                day + time <= existing.CheckInTime.Value)
                            {
                                result.SkippedCount++;
                                result.Messages.Add($"{emp.Name}: وقت الانصراف قبل الحضور");
                                continue;
                            }

                            existing.CheckOutTime = day + time;
                            existing.IsAbsent = false;
                            existing.Notes = string.IsNullOrWhiteSpace(existing.Notes)
                                ? "انصراف سريع"
                                : existing.Notes;
                            ApplyCalculation(existing, emp, settings, rules);
                            await _context.SaveChangesAsync(cancellationToken);
                            result.SuccessCount++;
                            break;
                        }

                        var createdOut = new Attendance
                        {
                            EmployeeId = emp.EmployeeId,
                            Date = day,
                            IsAbsent = false,
                            CheckInTime = day + settings.WorkStartTime,
                            CheckOutTime = day + time,
                            Notes = "انصراف سريع (حضور افتراضي)"
                        };

                        if (createdOut.CheckOutTime <= createdOut.CheckInTime)
                        {
                            result.SkippedCount++;
                            result.Messages.Add($"{emp.Name}: وقت الانصراف قبل بداية الدوام");
                            continue;
                        }

                        ApplyCalculation(createdOut, emp, settings, rules);
                        _context.Attendances.Add(createdOut);
                        await _context.SaveChangesAsync(cancellationToken);
                        await _points.EnsureAttendancePointAsync(_context, emp.EmployeeId, createdOut.AttendanceId, day, false, cancellationToken);
                        await _context.SaveChangesAsync(cancellationToken);
                        result.SuccessCount++;
                        break;
                    }

                    case AttendancePunchMode.Absent:
                    {
                        if (existing != null)
                        {
                            result.SkippedCount++;
                            result.Messages.Add($"{emp.Name}: مسجّل مسبقاً");
                            continue;
                        }

                        var absent = new Attendance
                        {
                            EmployeeId = emp.EmployeeId,
                            Date = day,
                            IsAbsent = true,
                            CheckInTime = null,
                            CheckOutTime = null,
                            Notes = "غياب سريع"
                        };
                        ApplyCalculation(absent, emp, settings, rules);
                        _context.Attendances.Add(absent);
                        await _context.SaveChangesAsync(cancellationToken);
                        await _points.EnsureAttendancePointAsync(_context, emp.EmployeeId, absent.AttendanceId, day, true, cancellationToken);
                        await _context.SaveChangesAsync(cancellationToken);
                        result.SuccessCount++;
                        break;
                    }
                }
            }

            await tx.CommitAsync(cancellationToken);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }

        await _audit.LogAsync("BulkPunch", "Attendance", null,
            $"تاريخ {day:yyyy-MM-dd} — وضع {mode} — نجاح {result.SuccessCount} — تخطي {result.SkippedCount}");

        return result;
    }

    private static AttendanceDto ToDto(Attendance a, string employeeName) => new()
    {
        AttendanceId = a.AttendanceId,
        EmployeeId = a.EmployeeId,
        EmployeeName = employeeName,
        Date = a.Date,
        CheckInTime = a.CheckInTime,
        CheckOutTime = a.CheckOutTime,
        ExtraHours = a.ExtraHours,
        LateMinutes = a.LateMinutes,
        WorkedHours = a.WorkedHours,
        LateDeductionValue = a.LateDeductionValue,
        OvertimeBonusValue = a.OvertimeBonusValue,
        Status = a.Status,
        IsAbsent = a.IsAbsent,
        Notes = a.Notes
    };
}
