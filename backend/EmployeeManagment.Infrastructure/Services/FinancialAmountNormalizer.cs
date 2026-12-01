using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>
/// Ensures monetary amounts use real IQD scale (thousands), not the legacy seed values (5/10/15/20).
/// Idempotent: runs only while defaults are still on the tiny seed scale.
/// </summary>
public class FinancialAmountNormalizer
{
    public const decimal RealDefaultLateDeduction = 5000m;
    public const decimal RealDefaultOvertimeHour = 5000m;
    public const decimal TinyAmountThreshold = 20m;

    private readonly AppDbContext _context;
    private readonly IAttendanceRecalculationService _recalculation;
    private readonly ILogger<FinancialAmountNormalizer> _logger;

    public FinancialAmountNormalizer(
        AppDbContext context,
        IAttendanceRecalculationService recalculation,
        ILogger<FinancialAmountNormalizer> logger)
    {
        _context = context;
        _recalculation = recalculation;
        _logger = logger;
    }

    public async Task EnsureRealIqScaleAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _context.SystemSettings.FirstOrDefaultAsync(s => s.SettingsId == 1, cancellationToken);
        if (settings == null) return;

        var needsScaleFix =
            settings.DefaultLateDeductionAmount <= TinyAmountThreshold ||
            settings.DefaultOvertimeHourAmount <= TinyAmountThreshold ||
            await _context.LateDeductionRules.AnyAsync(r => r.DeductionAmount > 0 && r.DeductionAmount <= TinyAmountThreshold, cancellationToken) ||
            await _context.Employees.AnyAsync(e =>
                (e.LateDeductionAmount > 0 && e.LateDeductionAmount <= TinyAmountThreshold) ||
                (e.OvertimeHourAmount > 0 && e.OvertimeHourAmount <= TinyAmountThreshold), cancellationToken);

        if (!needsScaleFix)
        {
            _logger.LogInformation("Financial amounts already use real IQD scale.");
            return;
        }

        _logger.LogWarning("Normalizing tiny seed amounts to real IQD values (×1000 / defaults 5000)...");

        if (settings.DefaultLateDeductionAmount <= TinyAmountThreshold)
            settings.DefaultLateDeductionAmount = RealDefaultLateDeduction;
        if (settings.DefaultOvertimeHourAmount <= TinyAmountThreshold)
            settings.DefaultOvertimeHourAmount = RealDefaultOvertimeHour;
        settings.UpdatedAt = DateTime.Now;

        var rules = await _context.LateDeductionRules.ToListAsync(cancellationToken);
        foreach (var rule in rules)
        {
            if (rule.DeductionAmount > 0 && rule.DeductionAmount <= TinyAmountThreshold)
                rule.DeductionAmount *= 1000m;
        }

        // Ensure the standard 4-tier ladder exists with real amounts if table is empty/incomplete
        if (rules.Count == 0)
        {
            _context.LateDeductionRules.AddRange(
                new Domain.Entities.LateDeductionRule { FromMinutes = 1, ToMinutes = 60, DeductionAmount = 5000m, SortOrder = 1, IsActive = true },
                new Domain.Entities.LateDeductionRule { FromMinutes = 61, ToMinutes = 120, DeductionAmount = 10000m, SortOrder = 2, IsActive = true },
                new Domain.Entities.LateDeductionRule { FromMinutes = 121, ToMinutes = 180, DeductionAmount = 15000m, SortOrder = 3, IsActive = true },
                new Domain.Entities.LateDeductionRule { FromMinutes = 181, ToMinutes = null, DeductionAmount = 20000m, SortOrder = 4, IsActive = true }
            );
        }

        var employees = await _context.Employees.ToListAsync(cancellationToken);
        foreach (var emp in employees)
        {
            if (emp.LateDeductionAmount <= TinyAmountThreshold)
                emp.LateDeductionAmount = RealDefaultLateDeduction;
            if (emp.OvertimeHourAmount <= TinyAmountThreshold)
                emp.OvertimeHourAmount = RealDefaultOvertimeHour;
        }

        await _context.SaveChangesAsync(cancellationToken);

        var recalc = await _recalculation.RecalculateAsync(cancellationToken: cancellationToken);
        _logger.LogInformation(
            "Amount normalization complete. Recalculated {Count} attendance rows. LateTotal={Late} OvertimeTotal={Ot}",
            recalc.ProcessedCount, recalc.TotalLateDeductions, recalc.TotalOvertimeBonuses);
    }
}
