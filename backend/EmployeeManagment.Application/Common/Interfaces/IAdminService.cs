using EmployeeManagment.Application.DTOs;

namespace EmployeeManagment.Application.Common.Interfaces;

/// <summary>All operations require ManageAdmins.</summary>
public interface IAdminService
{
    Task<List<AdminDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AdminDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<AdminDto> CreateAsync(CreateAdminRequest request, CancellationToken cancellationToken = default);
    Task<AdminDto?> UpdateAsync(int id, UpdateAdminRequest request, CancellationToken cancellationToken = default);

    /// <summary>The main admin (AdminId = 1) cannot be deleted.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
