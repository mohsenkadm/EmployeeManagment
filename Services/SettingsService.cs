using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Services;

public class SettingsService
{
    public async Task<SystemSettings> GetAsync()
    {
        using var context = new AppDbContext();
        var settings = await context.SystemSettings.FirstOrDefaultAsync(s => s.SettingsId == 1);
        if (settings != null) return settings;

        settings = new SystemSettings();
        context.SystemSettings.Add(settings);
        await context.SaveChangesAsync();
        return settings;
    }

    public async Task<List<LateDeductionRule>> GetLateRulesAsync()
    {
        using var context = new AppDbContext();
        return await context.LateDeductionRules
            .Where(r => r.IsActive)
            .OrderBy(r => r.SortOrder)
            .ToListAsync();
    }

    public async Task SaveSettingsAsync(SystemSettings settings)
    {
        PermissionService.Require(AppPermission.ManageSettings);
        using var context = new AppDbContext();
        var existing = await context.SystemSettings.FirstAsync(s => s.SettingsId == 1);
        var oldPrice = existing.PointPrice;

        existing.WorkStartTime = settings.WorkStartTime;
        existing.WorkEndTime = settings.WorkEndTime;
        existing.LateGraceMinutes = settings.LateGraceMinutes;
        existing.DefaultLateDeductionAmount = settings.DefaultLateDeductionAmount;
        existing.DefaultOvertimeHourAmount = settings.DefaultOvertimeHourAmount;
        existing.OvertimeGraceMinutes = settings.OvertimeGraceMinutes;
        existing.PointPrice = settings.PointPrice;
        existing.UpdatedAt = DateTime.Now;

        if (oldPrice != settings.PointPrice)
        {
            context.PointPriceHistories.Add(new PointPriceHistory
            {
                PricePerPoint = settings.PointPrice,
                EffectiveFrom = DateTime.Now,
                ChangedByAdminId = AuthService.CurrentAdmin?.AdminId,
                Notes = $"تغيير السعر من {oldPrice} إلى {settings.PointPrice}"
            });
        }

        await context.SaveChangesAsync();
        await AuditService.LogAsync("Update", "SystemSettings", 1, "تحديث إعدادات النظام");
    }

    public async Task SaveLateRulesAsync(IEnumerable<LateDeductionRule> rules)
    {
        PermissionService.Require(AppPermission.ManageSettings);
        using var context = new AppDbContext();
        var existing = await context.LateDeductionRules.ToListAsync();
        context.LateDeductionRules.RemoveRange(existing);

        int order = 1;
        foreach (var rule in rules.OrderBy(r => r.FromMinutes))
        {
            context.LateDeductionRules.Add(new LateDeductionRule
            {
                FromMinutes = rule.FromMinutes,
                ToMinutes = rule.ToMinutes,
                DeductionAmount = rule.DeductionAmount,
                SortOrder = order++,
                IsActive = true
            });
        }

        await context.SaveChangesAsync();
        await AuditService.LogAsync("Update", "LateDeductionRule", null, "تحديث قواعد خصم التأخير");
    }
}
