namespace EmployeeManagment.Application.Common.Interfaces;

public interface IAuditService
{
    /// <summary>Writes an audit log entry. Never throws (audit failures must not break business flow).</summary>
    Task LogAsync(string action, string entityName, int? entityId = null, string? details = null, int? adminId = null, string? username = null);
}
