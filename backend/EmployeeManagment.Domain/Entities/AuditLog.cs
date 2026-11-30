using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public class AuditLog
{
    [Key]
    public int AuditLogId { get; set; }

    public int? AdminId { get; set; }

    [MaxLength(100)]
    public string? AdminUsername { get; set; }

    [Required]
    [MaxLength(50)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string EntityName { get; set; } = string.Empty;

    public int? EntityId { get; set; }

    [MaxLength(2000)]
    public string? Details { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.Now;
}
