using PGManagement.Application.DTOs.Tenants;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.Services;

public interface ITenantService
{
    Task<IReadOnlyList<TenantSummaryDto>> GetAllAsync(
        Guid? propertyId = null,
        TenantStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<TenantDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TenantDetailDto> CreateAsync(CreateTenantRequest request, CancellationToken cancellationToken = default);
    Task<TenantDetailDto> UpdateAsync(Guid id, UpdateTenantRequest request, CancellationToken cancellationToken = default);
    Task<TenantDetailDto> VacateAsync(Guid id, VacateTenantRequest request, CancellationToken cancellationToken = default);
}
