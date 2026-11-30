using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Application.DTOs;

public class EmployeeDto
{
    public int EmployeeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public SalaryType SalaryType { get; set; }
    public decimal LateDeductionAmount { get; set; }
    public decimal OvertimeHourAmount { get; set; }
    public string WorkAddress { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
}

/// <summary>Used for both create and update (WPF EmployeeDialog uses one form for both).</summary>
public class SaveEmployeeRequest
{
    public string Name { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public SalaryType SalaryType { get; set; } = SalaryType.Weekly;
    public decimal LateDeductionAmount { get; set; } = 5000m;
    public decimal OvertimeHourAmount { get; set; } = 5000m;
    public string WorkAddress { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
