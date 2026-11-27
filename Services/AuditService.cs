using EmployeeManagment.Data;
using EmployeeManagment.Models;

namespace EmployeeManagment.Services;

public static class AuditService
{
    public static async Task LogAsync(string action, string entityName, int? entityId = null, string? details = null, int? adminId = null, string? username = null)
    {
        try
        {
            var admin = AuthService.CurrentAdmin;
            using var context = new AppDbContext();
            context.AuditLogs.Add(new AuditLog
            {
                AdminId = adminId ?? admin?.AdminId,
                AdminUsername = username ?? admin?.Username,
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                Details = details,
                Timestamp = DateTime.Now
            });
            await context.SaveChangesAsync();
        }
        catch
        {
            // Never break business flow due to audit failure
        }
    }
}
