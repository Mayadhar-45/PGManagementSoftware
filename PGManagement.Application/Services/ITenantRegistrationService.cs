using PGManagement.Application.DTOs.Registrations;
using PGManagement.Application.DTOs.Tenants;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.Services;

public interface ITenantRegistrationService
{
    Task<CreateRegistrationLinkResponse> CreateLinkAsync(
        CreateRegistrationLinkRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RegistrationSummaryDto>> GetAllAsync(
        Guid? propertyId = null,
        RegistrationStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<RegistrationDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task RevokeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TenantDetailDto> ApproveAsync(Guid id, ApproveRegistrationRequest request, CancellationToken cancellationToken = default);
    Task RejectAsync(Guid id, RejectRegistrationRequest request, CancellationToken cancellationToken = default);

    // Public link-based workflows (no owner login)
    Task<PublicRegistrationContextDto> GetPublicContextAsync(string rawToken, CancellationToken cancellationToken = default);

    Task<TenantDocumentDto> UploadPublicDocumentAsync(
        string rawToken,
        DocumentType documentType,
        Stream fileStream,
        string originalFileName,
        string contentType,
        long fileSizeBytes,
        CancellationToken cancellationToken = default);

    Task SubmitPublicAsync(
        string rawToken,
        SubmitPublicRegistrationRequest request,
        CancellationToken cancellationToken = default);
}
