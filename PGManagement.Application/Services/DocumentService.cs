using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class DocumentService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    IFileStorageService fileStorageService,
    IAuditLogService auditLogService) : IDocumentService
{
    public async Task<DocumentDownloadResult> DownloadAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        // Automatically scoped to OrganizationId via global query filter
        var document = await dbContext.TenantDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken)
            ?? throw new NotFoundException("Document not found.");

        var stream = await fileStorageService.OpenReadAsync(document.StorageRelativePath, cancellationToken);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "DocumentDownloaded",
            nameof(TenantDocument),
            document.Id,
            new { document.OriginalFileName },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new DocumentDownloadResult(stream, document.ContentType, document.OriginalFileName);
    }
}
