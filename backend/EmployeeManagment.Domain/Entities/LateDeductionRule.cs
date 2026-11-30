using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public class LateDeductionRule
{
    [Key]
    public int RuleId { get; set; }

    /// <summary>Minutes late from (inclusive), after grace period is already excluded from LateMinutes.</summary>
    public int FromMinutes { get; set; }

    /// <summary>Minutes late to (inclusive). Null means open-ended.</summary>
    public int? ToMinutes { get; set; }

    public decimal DeductionAmount { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
