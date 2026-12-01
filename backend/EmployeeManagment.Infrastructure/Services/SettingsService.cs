using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>Port of WPF SettingsService (+ SettingsView parsing rules).</summary>
public class SettingsService : ISettingsService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly IAttendanceRecalculationService _attendanceRecalculation;

    public SettingsService(
        AppDbContext context,
        ICurrentUserService currentUser,
        IAuditService audit,
        IAttendanceRecalculationService attendanceRecalculation)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
        _attendanceRecalculation = attendanceRecalculation;
    }

    public async Task<SystemSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await GetOrCreateAsync(cancellationToken);
        return ToDto(settings);
    }

    public async Task<List<LateDeductionRuleDto>> GetLateRulesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.LateDeductionRules.AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.SortOrder)
            .Select(r => new LateDeductionRuleDto
            {
                FromMinutes = r.FromMinutes,
                ToMinutes = r.ToMinutes,
                DeductionAmount = r.DeductionAmount,
                SortOrder = r.SortOrder
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<SystemSettingsDto> SaveSettingsAsync(SaveSettingsRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageSettings, cancellationToken);

        if (request.LateGraceMinutes < 0 || request.OvertimeGraceMinutes < 0)
            throw new ValidationException("دقائق السماح يجب ألا تكون سالبة");
        if (request.DefaultLateDeductionAmount < 0 || request.DefaultOvertimeHourAmount < 0 || request.PointPrice < 0)
            throw new ValidationException("المبالغ يجب ألا تكون سالبة");

        var existing = await GetOrCreateAsync(cancellationToken);
        var oldPrice = existing.PointPrice;

        existing.WorkStartTime = request.WorkStartTime;
        existing.WorkEndTime = request.WorkEndTime;
        existing.LateGraceMinutes = request.LateGraceMinutes;
        existing.DefaultLateDeductionAmount = request.DefaultLateDeductionAmount;
        existing.DefaultOvertimeHourAmount = request.DefaultOvertimeHourAmount;
        existing.OvertimeGraceMinutes = request.OvertimeGraceMinutes;
        existing.PointPrice = request.PointPrice;
        existing.UpdatedAt = DateTime.Now;

        if (oldPrice != request.PointPrice)
        {
            _context.PointPriceHistories.Add(new PointPriceHistory
            {
                PricePerPoint = request.PointPrice,
                EffectiveFrom = DateTime.Now,
                ChangedByAdminId = _currentUser.AdminId,
                Notes = $"تغيير السعر من {oldPrice} إلى {request.PointPrice}"
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
        // Keep stored attendance money fields aligned with the new rates
        await _attendanceRecalculation.RecalculateAsync(cancellationToken: cancellationToken);
        await _audit.LogAsync("Update", "SystemSettings", 1, "تحديث إعدادات النظام وإعادة احتساب الحضور");
        return ToDto(existing);
    }

    public async Task<List<LateDeductionRuleDto>> SaveLateRulesAsync(SaveLateRulesRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageSettings, cancellationToken);

        var rules = request.Rules ?? new List<LateDeductionRuleInput>();
        foreach (var rule in rules)
        {
            if (rule.FromMinutes < 0 || (rule.ToMinutes.HasValue && rule.ToMinutes.Value < rule.FromMinutes))
                throw new ValidationException("نطاق دقائق التأخير غير صحيح");
            if (rule.DeductionAmount < 0)
                throw new ValidationException("مبلغ الخصم يجب ألا يكون سالباً");
        }

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var existing = await _context.LateDeductionRules.ToListAsync(cancellationToken);
            _context.LateDeductionRules.RemoveRange(existing);

            var order = 1;
            foreach (var rule in rules.OrderBy(r => r.FromMinutes))
            {
                _context.LateDeductionRules.Add(new LateDeductionRule
                {
                    FromMinutes = rule.FromMinutes,
                    ToMinutes = rule.ToMinutes,
                    DeductionAmount = rule.DeductionAmount,
                    SortOrder = order++,
                    IsActive = true
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }

        await _attendanceRecalculation.RecalculateAsync(cancellationToken: cancellationToken);
        await _audit.LogAsync("Update", "LateDeductionRule", null, "تحديث قواعد خصم التأخير وإعادة احتساب الحضور");
        return await GetLateRulesAsync(cancellationToken);
    }

    private async Task<SystemSettings> GetOrCreateAsync(CancellationToken cancellationToken)
    {
        var settings = await _context.SystemSettings.FirstOrDefaultAsync(s => s.SettingsId == 1, cancellationToken);
        if (settings != null) return settings;

        settings = new SystemSettings();
        _context.SystemSettings.Add(settings);
        await _context.SaveChangesAsync(cancellationToken);
        return settings;
    }

    private static SystemSettingsDto ToDto(SystemSettings s) => new()
    {
        WorkStartTime = s.WorkStartTime,
        WorkEndTime = s.WorkEndTime,
        LateGraceMinutes = s.LateGraceMinutes,
        OvertimeGraceMinutes = s.OvertimeGraceMinutes,
        DefaultLateDeductionAmount = s.DefaultLateDeductionAmount,
        DefaultOvertimeHourAmount = s.DefaultOvertimeHourAmount,
        PointPrice = s.PointPrice,
        UpdatedAt = s.UpdatedAt
    };
}
