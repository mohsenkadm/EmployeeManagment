using System.ComponentModel.DataAnnotations;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Domain.Entities;

public class PointTypeDefinition
{
    [Key]
    public int PointTypeId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    public int DefaultValue { get; set; } = 1;

    public PointEffect Effect { get; set; } = PointEffect.Add;

    public PointCategory Category { get; set; } = PointCategory.Positive;

    public bool IsActive { get; set; } = true;

    public virtual ICollection<PointLedger> Ledgers { get; set; } = new List<PointLedger>();
}
