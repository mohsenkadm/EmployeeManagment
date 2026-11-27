using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Services;

public class PointsService
{
    public async Task EnsureAttendancePointAsync(AppDbContext context, int employeeId, int attendanceId, DateTime date, bool isAbsent)
    {
        var key = $"ATTEND:{attendanceId}";
        var existing = await context.PointLedgers.FirstOrDefaultAsync(p => p.IdempotencyKey == key);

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
            .FirstOrDefaultAsync(t => t.Name == "حضور يومي" && t.IsActive);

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
            CreatedByAdminId = AuthService.CurrentAdmin?.AdminId,
            Year = date.Year
        });
    }

    public async Task AddManualPointsAsync(int employeeId, int pointTypeId, int points, string? reason)
    {
        using var context = new AppDbContext();
        var type = await context.PointTypeDefinitions.FirstOrDefaultAsync(t => t.PointTypeId == pointTypeId && t.IsActive)
            ?? throw new InvalidOperationException("نوع النقاط غير موجود");

        if (type.Effect == PointEffect.Subtract)
            PermissionService.Require(AppPermission.DeductPoints);
        else
            PermissionService.Require(AppPermission.AddPoints);

        var ledger = new PointLedger
        {
            EmployeeId = employeeId,
            PointTypeId = pointTypeId,
            Points = Math.Abs(points),
            Effect = type.Effect,
            Source = type.Category == PointCategory.Administrative ? PointSource.Administrative
                : type.Effect == PointEffect.Subtract ? PointSource.Penalty
                : PointSource.Manual,
            Reason = reason,
            CreatedAt = DateTime.Now,
            CreatedByAdminId = AuthService.CurrentAdmin?.AdminId,
            Year = DateTime.Now.Year
        };

        context.PointLedgers.Add(ledger);
        await context.SaveChangesAsync();
        await AuditService.LogAsync("AddPoints", "PointLedger", ledger.PointLedgerId,
            $"موظف {employeeId}: {ledger.SignedPoints} نقطة — {reason}");
    }

    public async Task<int> GetBalanceAsync(int employeeId, int? year = null)
    {
        using var context = new AppDbContext();
        var query = context.PointLedgers.Where(p => p.EmployeeId == employeeId);
        if (year.HasValue) query = query.Where(p => p.Year == year.Value);

        var items = await query.ToListAsync();
        return items.Sum(p => p.SignedPoints);
    }

    public async Task MigrateLegacyRewardsAsync()
    {
        using var context = new AppDbContext();
        var legacy = await context.AnnualRewards.AsNoTracking().ToListAsync();
        foreach (var item in legacy)
        {
            var key = $"LEGACY:{item.RewardId}";
            if (await context.PointLedgers.AnyAsync(p => p.IdempotencyKey == key))
                continue;

            context.PointLedgers.Add(new PointLedger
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
        }
        await context.SaveChangesAsync();
    }
}
