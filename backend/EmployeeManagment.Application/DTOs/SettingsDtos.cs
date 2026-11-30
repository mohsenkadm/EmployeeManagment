namespace EmployeeManagment.Application.DTOs;

public class SystemSettingsDto
{
    /// <summary>Time of day, e.g. "07:00:00".</summary>
    public TimeSpan WorkStartTime { get; set; }

    public TimeSpan WorkEndTime { get; set; }
    public int LateGraceMinutes { get; set; }
    public int OvertimeGraceMinutes { get; set; }
    public decimal DefaultLateDeductionAmount { get; set; }
    public decimal DefaultOvertimeHourAmount { get; set; }
    public decimal PointPrice { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class SaveSettingsRequest
{
    public TimeSpan WorkStartTime { get; set; }
    public TimeSpan WorkEndTime { get; set; }
    public int LateGraceMinutes { get; set; }
    public int OvertimeGraceMinutes { get; set; }
    public decimal DefaultLateDeductionAmount { get; set; }
    public decimal DefaultOvertimeHourAmount { get; set; }
    public decimal PointPrice { get; set; }
}

public class LateDeductionRuleDto
{
    public int FromMinutes { get; set; }

    /// <summary>Null means open-ended.</summary>
    public int? ToMinutes { get; set; }

    public decimal DeductionAmount { get; set; }
    public int SortOrder { get; set; }
}

public class SaveLateRulesRequest
{
    public List<LateDeductionRuleInput> Rules { get; set; } = new();
}

public class LateDeductionRuleInput
{
    public int FromMinutes { get; set; }
    public int? ToMinutes { get; set; }
    public decimal DeductionAmount { get; set; }
}
