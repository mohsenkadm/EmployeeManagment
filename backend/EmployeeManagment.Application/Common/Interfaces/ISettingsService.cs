using EmployeeManagment.Application.DTOs;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface ISettingsService
{
    /// <summary>Creates the default settings row when missing (as WPF SettingsService.GetAsync).</summary>
    Task<SystemSettingsDto> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Active rules ordered by SortOrder.</summary>
    Task<List<LateDeductionRuleDto>> GetLateRulesAsync(CancellationToken cancellationToken = default);

    /// <summary>Requires ManageSettings. Records a PointPriceHistory row when the point price changes.</summary>
    Task<SystemSettingsDto> SaveSettingsAsync(SaveSettingsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Requires ManageSettings. Replaces all rules (ordered by FromMinutes, SortOrder renumbered from 1).</summary>
    Task<List<LateDeductionRuleDto>> SaveLateRulesAsync(SaveLateRulesRequest request, CancellationToken cancellationToken = default);
}
