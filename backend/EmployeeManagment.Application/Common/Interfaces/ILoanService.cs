using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface ILoanService
{
    /// <param name="type">all | Weekly | Monthly (Monthly includes legacy Installment loans)</param>
    Task<LoanListResultDto> GetLoansAsync(string? search, string? type, CancellationToken cancellationToken = default);

    Task<LoanDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<InstallmentPageDto> GetInstallmentsAsync(InstallmentQuery query, CancellationToken cancellationToken = default);

    /// <summary>Requires AddLoan. Creates the loan and its installment schedule in one transaction.</summary>
    Task<LoanDto> CreateLoanAsync(CreateLoanRequest request, CancellationToken cancellationToken = default);

    /// <summary>Requires AddLoan. Only notes can be edited (as WPF).</summary>
    Task<LoanDto?> UpdateNotesAsync(int id, UpdateLoanRequest request, CancellationToken cancellationToken = default);

    /// <summary>Requires AddLoan (WPF had no explicit check). Deletes payments, installments and the loan.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Requires PayInstallment. Runs in a transaction.</summary>
    Task<LoanPaymentDto> PayInstallmentAsync(int installmentId, PayInstallmentRequest request, CancellationToken cancellationToken = default);
}
