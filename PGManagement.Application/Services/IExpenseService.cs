using PGManagement.Application.DTOs.Expenses;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.Services;

public interface IExpenseService
{
    Task<IReadOnlyList<ExpenseDto>> GetAllAsync(
        Guid? propertyId = null,
        ExpenseCategory? category = null,
        int? year = null,
        int? month = null,
        CancellationToken cancellationToken = default);

    Task<ExpenseDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ExpenseDto> CreateAsync(CreateExpenseRequest request, CancellationToken cancellationToken = default);
    Task<ExpenseDto> UpdateAsync(Guid id, UpdateExpenseRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
