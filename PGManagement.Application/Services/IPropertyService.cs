using PGManagement.Application.DTOs.Properties;

namespace PGManagement.Application.Services;

public interface IPropertyService
{
    Task<IReadOnlyList<PropertyDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PropertyDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PropertyDto> CreateAsync(CreatePropertyRequest request, CancellationToken cancellationToken = default);
    Task<PropertyDto> UpdateAsync(Guid id, UpdatePropertyRequest request, CancellationToken cancellationToken = default);
}
