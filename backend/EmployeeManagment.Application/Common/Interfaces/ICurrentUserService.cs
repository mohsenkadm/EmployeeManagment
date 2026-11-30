using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Application.Common.Interfaces;

/// <summary>
/// Replacement for the WPF static AuthService.CurrentAdmin.
/// Identity comes from the current request's claims; permission flags come from the Admin entity.
/// </summary>
public interface ICurrentUserService
{
    int? AdminId { get; }
    string? Username { get; }
    bool IsAuthenticated { get; }

    /// <summary>Loads the current Admin entity (with all permission flags). Null if not authenticated or not found.</summary>
    Task<Admin?> GetAdminAsync(CancellationToken cancellationToken = default);

    /// <summary>Same semantics as WPF PermissionService.Has.</summary>
    Task<bool> HasPermissionAsync(AppPermission permission, CancellationToken cancellationToken = default);

    /// <summary>Same semantics as WPF PermissionService.Require (throws UnauthorizedAccessException).</summary>
    Task RequirePermissionAsync(AppPermission permission, CancellationToken cancellationToken = default);
}
