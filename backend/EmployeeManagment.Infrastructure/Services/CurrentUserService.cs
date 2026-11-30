using System.Security.Claims;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>
/// Replaces the WPF static AuthService.CurrentAdmin / PermissionService.
/// Identity is read from the HTTP context claims; permission flags are read from the Admin entity
/// (permission claims can be added to the JWT later).
/// </summary>
public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AppDbContext _context;

    private bool _adminLoaded;
    private Admin? _admin;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor, AppDbContext context)
    {
        _httpContextAccessor = httpContextAccessor;
        _context = context;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public int? AdminId
    {
        get
        {
            var value = User?.FindFirst("adminId")?.Value
                        ?? User?.FindFirst("sub")?.Value
                        ?? User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public string? Username =>
        User?.FindFirst("unique_name")?.Value
        ?? User?.FindFirst(ClaimTypes.Name)?.Value
        ?? User?.FindFirst("name")?.Value;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true && AdminId != null;

    public async Task<Admin?> GetAdminAsync(CancellationToken cancellationToken = default)
    {
        if (_adminLoaded) return _admin;

        var id = AdminId;
        if (id != null)
        {
            _admin = await _context.Admins.AsNoTracking()
                .FirstOrDefaultAsync(a => a.AdminId == id.Value, cancellationToken);
        }

        _adminLoaded = true;
        return _admin;
    }

    public async Task<bool> HasPermissionAsync(AppPermission permission, CancellationToken cancellationToken = default)
    {
        var admin = await GetAdminAsync(cancellationToken);
        return AdminPermissionMapper.Has(admin, permission);
    }

    public async Task RequirePermissionAsync(AppPermission permission, CancellationToken cancellationToken = default)
    {
        var admin = await GetAdminAsync(cancellationToken);
        AdminPermissionMapper.Require(admin, permission);
    }
}
