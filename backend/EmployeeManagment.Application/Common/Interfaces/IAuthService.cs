using EmployeeManagment.Application.DTOs;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface IAuthService
{
    /// <summary>Returns admin info when credentials are valid and the admin is active; otherwise null.</summary>
    Task<AdminInfoDto?> LoginAsync(string username, string password, CancellationToken cancellationToken = default);
}
