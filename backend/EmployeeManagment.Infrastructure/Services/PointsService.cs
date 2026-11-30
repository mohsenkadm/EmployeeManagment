using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>Port of WPF PointsService + the point-ledger queries of RewardsView / PointEntryDialog.</summary>
public class PointsService : IPointsService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public PointsService(AppDbContext context, ICurrentUserService currentUser, IAuditService audit)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task EnsureAttendancePointAsync(IAppDbContext context, int employeeId, int attendanceId, DateTime date, bool isAbsent, CancellationToken cancellationToken = default)
    {
        var key = $"ATTEND:{attendanceId}";
        var existing = await context.PointLedgers.FirstOrDefaultAsync(p => p.IdempotencyKey == key, cancellationToken);

        if (isAbsent)
        {
            if (existing != null)
            {
                context.PointLedgers.Remove(existing);
            }
            return;
        }

        if (existing != null) return;

        var attendanceType = await context.PointTypeDefinitions
            .FirstOrDefaultAsync(t => t.Name == "حضور يومي" && t.IsActive, cancellationToken);

        context.PointLedgers.Add(new PointLedger
        {
            EmployeeId = employeeId,
            PointTypeId = attendanceType?.PointTypeId,
            Points = attendanceType?.DefaultValue ?? 1,
            Effect = PointEffect.Add,
            Source = PointSource.AttendanceAuto,
            IdempotencyKey = key,
            Reason = "نقطة حضور تلقائية",
            CreatedAt = date.Date,
            CreatedByAdminId = _currentUser.AdminId,
            Year = date.Year
        });
    }

    public async Task<PointLedgerDto> AddManualPointsAsync(AddPointsRequest request, CancellationToken cancellationToken = default)
    {
        if (request.EmployeeId <= 0 || request.PointTypeId <= 0)
            throw new ValidationException("اختر الموظف ونوع النقاط");
        if (request.Points <= 0)
            throw new ValidationException("عدد نقاط غير صالح");

        var type = await _context.PointTypeDefinitions
            .FirstOrDefaultAsync(t => t.PointTypeId == request.PointTypeId && t.IsActive, cancellationToken)
            ?? throw new ValidationException("نوع النقاط غير موجود");

        if (type.Effect == PointEffect.Subtract)
            await _currentUser.RequirePermissionAsync(AppPermission.DeductPoints, cancellationToken);
        else
            await _currentUser.RequirePermissionAsync(AppPermission.AddPoints, cancellationToken);

        var employee = await _context.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == request.EmployeeId, cancellationToken)
            ?? throw new KeyNotFoundException("الموظف غير موجود.");

        var reason = request.Reason?.Trim();
        if (reason != null && reason.Length > 300)
            throw new ValidationException("السبب يجب ألا يتجاوز 300 حرف");

        var ledger = new PointLedger
        {
            EmployeeId = request.EmployeeId,
            PointTypeId = request.PointTypeId,
            Points = Math.Abs(request.Points),
            Effect = type.Effect,
            Source = type.Category == PointCategory.Administrative ? PointSource.Administrative
                : type.Effect == PointEffect.Subtract ? PointSource.Penalty
                : PointSource.Manual,
            Reason = reason,
            CreatedAt = DateTime.Now,
            CreatedByAdminId = _currentUser.AdminId,
            Year = DateTime.Now.Year
        };

        _context.PointLedgers.Add(ledger);
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("AddPoints", "PointLedger", ledger.PointLedgerId,
            $"موظف {request.EmployeeId}: {ledger.SignedPoints} نقطة — {reason}");

        return ToDto(ledger, employee.Name, type.Name);
    }

    public async Task<PointBalanceDto> GetBalanceAsync(int employeeId, int? year, CancellationToken cancellationToken = default)
    {
        var query = _context.PointLedgers.AsNoTracking().Where(p => p.EmployeeId == employeeId);
        if (year.HasValue) query = query.Where(p => p.Year == year.Value);

        // SignedPoints is a computed CLR property: aggregate in SQL with the same logic
        var balance = await query.SumAsync(p => p.Effect == PointEffect.Add ? p.Points : -p.Points, cancellationToken);
        return new PointBalanceDto { EmployeeId = employeeId, Year = year, Balance = balance };
    }

    public async Task<PointLedgerResultDto> GetLedgerAsync(int year, string? search, CancellationToken cancellationToken = default)
    {
        var query = _context.PointLedgers.AsNoTracking()
            .Include(p => p.Employee)
            .Include(p => p.PointType)
            .Where(p => p.Year == year);

        search = search?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Employee!.Name.Contains(search));

        var items = await query.OrderByDescending(p => p.CreatedAt).Take(500).ToListAsync(cancellationToken);

        return new PointLedgerResultDto
        {
            Year = year,
            Items = items.Select(p => ToDto(p, p.Employee?.Name ?? "-", p.PointType?.Name)).ToList(),
            TotalSignedPoints = items.Sum(p => p.SignedPoints)
        };
    }

    public async Task<List<PointTypeDto>> GetPointTypesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.PointTypeDefinitions.AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.Name)
            .Select(t => new PointTypeDto
            {
                PointTypeId = t.PointTypeId,
                Name = t.Name,
                Description = t.Description,
                DefaultValue = t.DefaultValue,
                Effect = t.Effect,
                Category = t.Category,
                IsActive = t.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<int> MigrateLegacyRewardsAsync(CancellationToken cancellationToken = default)
    {
        var legacy = await _context.AnnualRewards.AsNoTracking().ToListAsync(cancellationToken);
        var migrated = 0;
        foreach (var item in legacy)
        {
            var key = $"LEGACY:{item.RewardId}";
            if (await _context.PointLedgers.AnyAsync(p => p.IdempotencyKey == key, cancellationToken))
                continue;

            _context.PointLedgers.Add(new PointLedger
            {
                EmployeeId = item.EmployeeId,
                Points = Math.Abs(item.Points),
                Effect = item.Points >= 0 ? PointEffect.Add : PointEffect.Subtract,
                Source = PointSource.Legacy,
                IdempotencyKey = key,
                Reason = $"ترحيل من النظام القديم: {item.PointType}",
                CreatedAt = item.RecordedDate,
                Year = item.Year
            });
            migrated++;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return migrated;
    }

    private static PointLedgerDto ToDto(PointLedger p, string employeeName, string? pointTypeName) => new()
    {
        PointLedgerId = p.PointLedgerId,
        EmployeeId = p.EmployeeId,
        EmployeeName = employeeName,
        PointTypeId = p.PointTypeId,
        PointTypeName = pointTypeName,
        Points = p.Points,
        SignedPoints = p.SignedPoints,
        Effect = p.Effect,
        Source = p.Source,
        Reason = p.Reason,
        CreatedAt = p.CreatedAt,
        Year = p.Year
    };
}
