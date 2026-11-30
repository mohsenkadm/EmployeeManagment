using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>Port of WPF LeavesView / LeaveDialog logic. Mutations require ManageLeaves.</summary>
public class LeaveService : ILeaveService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public LeaveService(AppDbContext context, ICurrentUserService currentUser, IAuditService audit)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<LeaveListResultDto> GetAsync(LeaveQuery query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _context.Leaves.AsNoTracking().AsQueryable();

        // Stats over all leaves (WPF UpdateStats)
        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var stats = new LeaveStatsDto
        {
            Total = await baseQuery.CountAsync(cancellationToken),
            Approved = await baseQuery.CountAsync(l => l.IsApproved, cancellationToken),
            Pending = await baseQuery.CountAsync(l => !l.IsApproved, cancellationToken),
            DaysThisMonth = await baseQuery
                .Where(l => l.StartDate < monthEnd && l.EndDate >= monthStart)
                .SumAsync(l => (int?)l.TotalDays, cancellationToken) ?? 0
        };

        var filtered = baseQuery;
        var search = query.Search?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(l =>
                l.Employee!.Name.Contains(search) ||
                (l.Reason != null && l.Reason.Contains(search)));
        }

        if (query.LeaveType.HasValue)
        {
            var type = query.LeaveType.Value;
            filtered = filtered.Where(l => l.LeaveType == type);
        }

        var status = query.Status?.Trim();
        if (!string.IsNullOrEmpty(status) && status != "all")
        {
            filtered = status == "approved"
                ? filtered.Where(l => l.IsApproved)
                : filtered.Where(l => !l.IsApproved);
        }

        if (query.From.HasValue)
        {
            var from = query.From.Value.Date;
            filtered = filtered.Where(l => l.EndDate >= from);
        }

        if (query.To.HasValue)
        {
            var toExclusive = query.To.Value.Date.AddDays(1);
            filtered = filtered.Where(l => l.StartDate < toExclusive);
        }

        var leaves = await filtered
            .Include(l => l.Employee)
            .OrderByDescending(l => l.StartDate)
            .ThenByDescending(l => l.LeaveId)
            .ToListAsync(cancellationToken);

        return new LeaveListResultDto
        {
            Items = leaves.Select(l => ToDto(l, l.Employee?.Name ?? "-")).ToList(),
            Stats = stats
        };
    }

    public async Task<LeaveDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var leave = await _context.Leaves.AsNoTracking().Include(l => l.Employee)
            .FirstOrDefaultAsync(l => l.LeaveId == id, cancellationToken);
        return leave == null ? null : ToDto(leave, leave.Employee?.Name ?? "-");
    }

    public async Task<LeaveDto> CreateAsync(SaveLeaveRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageLeaves, cancellationToken);
        Validate(request);

        var employee = await _context.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == request.EmployeeId, cancellationToken)
            ?? throw new ValidationException("الرجاء اختيار العامل");

        var leave = new Leave();
        Apply(leave, request);
        _context.Leaves.Add(leave);
        await _context.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync("Create", "Leave", leave.LeaveId, $"{employee.Name} — {leave.TotalDays} يوم");
        return ToDto(leave, employee.Name);
    }

    public async Task<LeaveDto?> UpdateAsync(int id, SaveLeaveRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageLeaves, cancellationToken);
        Validate(request);

        var employee = await _context.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == request.EmployeeId, cancellationToken)
            ?? throw new ValidationException("الرجاء اختيار العامل");

        var existing = await _context.Leaves.FirstOrDefaultAsync(l => l.LeaveId == id, cancellationToken);
        if (existing == null) return null;

        Apply(existing, request);
        await _context.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync("Update", "Leave", id, $"{employee.Name} — {existing.TotalDays} يوم");
        return ToDto(existing, employee.Name);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageLeaves, cancellationToken);

        var leave = await _context.Leaves.FirstOrDefaultAsync(l => l.LeaveId == id, cancellationToken);
        if (leave == null) return false;

        _context.Leaves.Remove(leave);
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("Delete", "Leave", id, null);
        return true;
    }

    /// <summary>WPF LeaveDialog.ValidateInputs.</summary>
    private static void Validate(SaveLeaveRequest request)
    {
        if (request.EmployeeId <= 0)
            throw new ValidationException("الرجاء اختيار العامل");
        if (request.StartDate == default || request.EndDate == default)
            throw new ValidationException("الرجاء اختيار تاريخ البداية والنهاية");
        if (request.EndDate.Date < request.StartDate.Date)
            throw new ValidationException("تاريخ النهاية يجب أن يكون بعد تاريخ البداية");
        if (request.TotalDays.HasValue && request.TotalDays.Value < 1)
            throw new ValidationException("الرجاء إدخال عدد أيام صحيح");
        if (!Enum.IsDefined(request.LeaveType))
            throw new ValidationException("نوع الإجازة غير صحيح");
        if (request.Reason != null && request.Reason.Trim().Length > 500)
            throw new ValidationException("السبب يجب ألا يتجاوز 500 حرف");
    }

    private static void Apply(Leave leave, SaveLeaveRequest request)
    {
        var start = request.StartDate.Date;
        var end = request.EndDate.Date;

        leave.EmployeeId = request.EmployeeId;
        leave.StartDate = start;
        leave.EndDate = end;
        // WPF LeaveDialog.ResolveTotalDays
        leave.TotalDays = request.TotalDays is >= 1 ? request.TotalDays.Value : Math.Max(1, (end - start).Days + 1);
        leave.IsApproved = request.IsApproved;
        leave.Reason = request.Reason?.Trim() ?? string.Empty;
        leave.LeaveType = request.LeaveType;
    }

    public static string LeaveTypeLabel(LeaveType type) => type switch
    {
        LeaveType.Sick => "مرضية",
        LeaveType.Annual => "سنوية",
        LeaveType.Emergency => "طارئة",
        LeaveType.Unpaid => "بدون راتب",
        _ => type.ToString()
    };

    private static LeaveDto ToDto(Leave l, string employeeName) => new()
    {
        LeaveId = l.LeaveId,
        EmployeeId = l.EmployeeId,
        EmployeeName = employeeName,
        LeaveType = l.LeaveType,
        LeaveTypeText = LeaveTypeLabel(l.LeaveType),
        StartDate = l.StartDate,
        EndDate = l.EndDate,
        TotalDays = l.TotalDays,
        IsApproved = l.IsApproved,
        StatusText = l.IsApproved ? "معتمدة" : "بانتظار الاعتماد",
        Reason = l.Reason ?? string.Empty
    };
}
