using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly DbContextOptions<AppDbContext> _options;
    private readonly ICurrentUserService _currentUser;

    public AuditService(DbContextOptions<AppDbContext> options, ICurrentUserService currentUser)
    {
        _options = options;
        _currentUser = currentUser;
    }

    public async Task LogAsync(string action, string entityName, int? entityId = null, string? details = null, int? adminId = null, string? username = null)
    {
        try
        {
            // Separate context (as in WPF) so audit failures never affect the caller's unit of work
            await using var context = new AppDbContext(_options);
            context.AuditLogs.Add(new AuditLog
            {
                AdminId = adminId ?? _currentUser.AdminId,
                AdminUsername = username ?? _currentUser.Username,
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
