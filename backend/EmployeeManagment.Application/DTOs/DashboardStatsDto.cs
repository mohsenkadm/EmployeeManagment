namespace EmployeeManagment.Application.DTOs;

/// <summary>The 8 stat cards from the WPF DashboardView.</summary>
public class DashboardStatsDto
{
    /// <summary>StatEmployees</summary>
    public int TotalEmployees { get; set; }
    /// <summary>StatPresent</summary>
    public int PresentToday { get; set; }
    /// <summary>StatAbsent</summary>
    public int AbsentToday { get; set; }
    /// <summary>StatLate</summary>
    public int LateToday { get; set; }
    /// <summary>StatPayrollTotal (sum of all payroll items' net salary)</summary>
    public decimal PayrollTotal { get; set; }
    /// <summary>StatPayrollPaid (sum of all payroll items' paid amount)</summary>
    public decimal PayrollPaid { get; set; }
    /// <summary>StatOverdueInstallments</summary>
    public int OverdueInstallments { get; set; }
    /// <summary>StatRewardsDue (current year)</summary>
    public decimal RewardsDue { get; set; }
}
