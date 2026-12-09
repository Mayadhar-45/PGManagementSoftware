using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Registrations;
using PGManagement.Application.DTOs.Tenants;
using PGManagement.Application.Services.Helpers;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class TenantRegistrationService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    ISecureTokenService secureTokenService,
    IFileStorageService fileStorageService,
    IFeatureEntitlementService entitlementService,
    IAuditLogService auditLogService,
    ITenantService tenantService) : ITenantRegistrationService
{
    private const int MaxDocumentsPerRegistration = 6;

    public async Task<CreateRegistrationLinkResponse> CreateLinkAsync(
        CreateRegistrationLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var property = await dbContext.Properties
            .FirstOrDefaultAsync(p => p.Id == request.PropertyId, cancellationToken)
            ?? throw new NotFoundException("Property not found.");

        if (request.PreferredRoomId.HasValue)
        {
            var roomExists = await dbContext.Rooms
                .AnyAsync(r => r.Id == request.PreferredRoomId.Value && r.PropertyId == property.Id, cancellationToken);

            if (!roomExists)
            {
                throw new NotFoundException("Preferred room was not found in this property.");
            }
        }

        if (request.PreferredBedId.HasValue)
        {
            if (!request.PreferredRoomId.HasValue)
            {
                throw new BadRequestException("PreferredRoomId is required when PreferredBedId is specified.");
            }

            var bedExists = await dbContext.Beds
                .AnyAsync(b => b.Id == request.PreferredBedId.Value && b.RoomId == request.PreferredRoomId.Value, cancellationToken);

            if (!bedExists)
            {
                throw new NotFoundException("Preferred bed was not found in the selected room.");
            }
        }

        var rawToken = secureTokenService.GenerateUrlToken();
        var tokenHash = secureTokenService.HashToken(rawToken);
        var expiresAt = DateTime.UtcNow.AddHours(request.ExpiryHours);

        var registration = new TenantRegistration
        {
            OrganizationId = orgId,
            PropertyId = property.Id,
            PreferredRoomId = request.PreferredRoomId,
            PreferredBedId = request.PreferredBedId,
            TokenHash = tokenHash,
            ExpiresAtUtc = expiresAt,
            IsRevoked = false,
            Status = RegistrationStatus.LinkGenerated
        };

        dbContext.TenantRegistrations.Add(registration);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "RegistrationLinkGenerated",
            nameof(TenantRegistration),
            registration.Id,
            new { property.Id, expiresAt },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateRegistrationLinkResponse(
            registration.Id,
            rawToken,
            $"/register/{rawToken}",
            expiresAt,
            registration.Status.ToString());
    }

    public async Task<IReadOnlyList<RegistrationSummaryDto>> GetAllAsync(
        Guid? propertyId = null,
        RegistrationStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var query = dbContext.TenantRegistrations
            .AsNoTracking()
            .Include(r => r.Property)
            .Include(r => r.Documents)
            .AsQueryable();

        if (propertyId.HasValue)
        {
            query = query.Where(r => r.PropertyId == propertyId.Value);
        }

        var items = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var projected = items.Select(r =>
        {
            var effectiveStatus = ResolveEffectiveStatus(r, now);
            return new RegistrationSummaryDto(
                r.Id,
                r.PropertyId,
                r.Property.Name,
                effectiveStatus.ToString(),
                r.ExpiresAtUtc,
                r.IsRevoked,
                r.FullName,
                r.MobileNumber,
                r.ExpectedJoiningDate,
                r.SubmittedAtUtc,
                r.Documents.Count,
                r.CreatedAtUtc);
        });

        if (status.HasValue)
        {
            projected = projected.Where(x => x.Status == status.Value.ToString());
        }

        return projected.ToList();
    }

    public async Task<RegistrationDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var registration = await dbContext.TenantRegistrations
            .AsNoTracking()
            .Include(r => r.Property)
            .Include(r => r.PreferredRoom)
            .Include(r => r.PreferredBed)
            .Include(r => r.Documents)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant registration not found.");

        var effectiveStatus = ResolveEffectiveStatus(registration, DateTime.UtcNow);
        var documents = registration.Documents
            .OrderBy(d => d.CreatedAtUtc)
            .Select(d => new TenantDocumentDto(
                d.Id,
                d.DocumentType.ToString(),
                d.OriginalFileName,
                d.ContentType,
                d.FileSizeBytes,
                d.CreatedAtUtc))
            .ToList();

        return new RegistrationDetailDto(
            registration.Id,
            registration.PropertyId,
            registration.Property.Name,
            registration.PreferredRoomId,
            registration.PreferredRoom?.RoomNumber,
            registration.PreferredBedId,
            registration.PreferredBed?.BedLabel,
            effectiveStatus.ToString(),
            registration.ExpiresAtUtc,
            registration.IsRevoked,
            registration.SubmittedAtUtc,
            registration.ReviewedAtUtc,
            registration.RejectionReason,
            registration.FullName,
            registration.MobileNumber,
            registration.Email,
            registration.DateOfBirth,
            registration.CurrentAddress,
            registration.PermanentAddress,
            registration.City,
            registration.State,
            registration.PinCode,
            registration.EmergencyContactName,
            registration.EmergencyContactRelationship,
            registration.EmergencyContactNumber,
            registration.ExpectedJoiningDate,
            documents);
    }

    public async Task RevokeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var registration = await dbContext.TenantRegistrations
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant registration not found.");

        if (registration.Status is RegistrationStatus.Approved or RegistrationStatus.Rejected)
        {
            throw new ConflictException("Cannot revoke an application that has already been reviewed.");
        }

        registration.IsRevoked = true;
        registration.Status = RegistrationStatus.Revoked;

        await auditLogService.LogAsync(
            orgId,
            userId,
            "RegistrationLinkRevoked",
            nameof(TenantRegistration),
            registration.Id,
            cancellationToken: cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TenantDetailDto> ApproveAsync(
        Guid id,
        ApproveRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var registration = await dbContext.TenantRegistrations
            .Include(r => r.Documents)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant registration not found.");

        if (registration.Status is not (RegistrationStatus.FormSubmitted or RegistrationStatus.PendingVerification))
        {
            throw new ConflictException(
                $"Only submitted applications can be approved. Current status: {registration.Status}.");
        }

        if (string.IsNullOrWhiteSpace(registration.FullName) || string.IsNullOrWhiteSpace(registration.MobileNumber))
        {
            throw new BadRequestException("Registration is missing required applicant details.");
        }

        await BedAllocationHelper.AllocateVacantBedAsync(
            dbContext,
            registration.PropertyId,
            request.RoomId,
            request.BedId,
            cancellationToken);

        var tenant = new Tenant
        {
            OrganizationId = orgId,
            PropertyId = registration.PropertyId,
            RoomId = request.RoomId,
            BedId = request.BedId,
            SourceRegistrationId = registration.Id,
            FullName = registration.FullName,
            MobileNumber = registration.MobileNumber,
            Email = registration.Email,
            DateOfBirth = registration.DateOfBirth,
            CurrentAddress = registration.CurrentAddress,
            PermanentAddress = registration.PermanentAddress,
            City = registration.City,
            State = registration.State,
            PinCode = registration.PinCode,
            EmergencyContactName = registration.EmergencyContactName,
            EmergencyContactRelationship = registration.EmergencyContactRelationship,
            EmergencyContactNumber = registration.EmergencyContactNumber,
            JoiningDate = request.JoiningDate,
            MonthlyRent = request.MonthlyRent,
            SecurityDeposit = request.SecurityDeposit,
            Status = TenantStatus.Active
        };

        dbContext.Tenants.Add(tenant);

        foreach (var document in registration.Documents)
        {
            document.TenantId = tenant.Id;
        }

        registration.Status = RegistrationStatus.Approved;
        registration.ReviewedAtUtc = DateTime.UtcNow;
        registration.ReviewedByUserId = userId;

        await auditLogService.LogAsync(
            orgId,
            userId,
            "RegistrationApproved",
            nameof(TenantRegistration),
            registration.Id,
            new { TenantId = tenant.Id, request.RoomId, request.BedId },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await tenantService.GetByIdAsync(tenant.Id, cancellationToken);
    }

    public async Task RejectAsync(
        Guid id,
        RejectRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var registration = await dbContext.TenantRegistrations
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant registration not found.");

        if (registration.Status is not (RegistrationStatus.FormSubmitted or RegistrationStatus.PendingVerification))
        {
            throw new ConflictException(
                $"Only submitted applications can be rejected. Current status: {registration.Status}.");
        }

        registration.Status = RegistrationStatus.Rejected;
        registration.RejectionReason = request.Reason.Trim();
        registration.ReviewedAtUtc = DateTime.UtcNow;
        registration.ReviewedByUserId = userId;

        await auditLogService.LogAsync(
            orgId,
            userId,
            "RegistrationRejected",
            nameof(TenantRegistration),
            registration.Id,
            new { Reason = registration.RejectionReason },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PublicRegistrationContextDto> GetPublicContextAsync(
        string rawToken,
        CancellationToken cancellationToken = default)
    {
        var registration = await LoadActiveUnsubmittedRegistrationAsync(rawToken, cancellationToken);

        var rooms = await dbContext.Rooms
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.OrganizationId == registration.OrganizationId
                        && r.PropertyId == registration.PropertyId
                        && r.Status != RoomStatus.Maintenance)
            .Include(r => r.Beds.Where(b => b.Status == BedStatus.Vacant))
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .ToListAsync(cancellationToken);

        var availableRooms = rooms
            .Where(r => r.Beds.Count > 0)
            .Select(r => new PublicRoomOptionDto(
                r.Id,
                r.RoomNumber,
                r.Floor,
                r.MonthlyRentPerBed,
                r.Beds.OrderBy(b => b.BedLabel)
                    .Select(b => new PublicBedOptionDto(b.Id, b.BedLabel))
                    .ToList()))
            .ToList();

        return new PublicRegistrationContextDto(
            registration.Property.Name,
            registration.Property.City,
            registration.PreferredRoomId,
            registration.PreferredRoom?.RoomNumber,
            registration.PreferredBedId,
            registration.PreferredBed?.BedLabel,
            registration.ExpiresAtUtc,
            availableRooms);
    }

    public async Task<TenantDocumentDto> UploadPublicDocumentAsync(
        string rawToken,
        DocumentType documentType,
        Stream fileStream,
        string originalFileName,
        string contentType,
        long fileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        var registration = await LoadActiveUnsubmittedRegistrationAsync(rawToken, cancellationToken);

        var currentDocCount = await dbContext.TenantDocuments
            .IgnoreQueryFilters()
            .CountAsync(d => d.TenantRegistrationId == registration.Id, cancellationToken);

        if (currentDocCount >= MaxDocumentsPerRegistration)
        {
            throw new BadRequestException($"Maximum {MaxDocumentsPerRegistration} documents are allowed per registration.");
        }

        var stored = await fileStorageService.SaveRegistrationDocumentAsync(
            registration.OrganizationId,
            registration.Id,
            fileStream,
            originalFileName,
            contentType,
            fileSizeBytes,
            cancellationToken);

        var document = new TenantDocument
        {
            OrganizationId = registration.OrganizationId,
            TenantRegistrationId = registration.Id,
            DocumentType = documentType,
            OriginalFileName = stored.OriginalFileName,
            StoredFileName = stored.StoredFileName,
            StorageRelativePath = stored.StorageRelativePath,
            ContentType = stored.ContentType,
            FileSizeBytes = stored.FileSizeBytes
        };

        dbContext.TenantDocuments.Add(document);

        await auditLogService.LogAsync(
            registration.OrganizationId,
            null,
            "RegistrationDocumentUploaded",
            nameof(TenantDocument),
            document.Id,
            new { registration.Id, DocumentType = documentType.ToString() },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new TenantDocumentDto(
            document.Id,
            document.DocumentType.ToString(),
            document.OriginalFileName,
            document.ContentType,
            document.FileSizeBytes,
            document.CreatedAtUtc);
    }

    public async Task SubmitPublicAsync(
        string rawToken,
        SubmitPublicRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        var registration = await LoadActiveUnsubmittedRegistrationAsync(rawToken, cancellationToken);

        if (request.PreferredRoomId.HasValue)
        {
            var roomValid = await dbContext.Rooms
                .IgnoreQueryFilters()
                .AnyAsync(r => r.Id == request.PreferredRoomId.Value
                               && r.OrganizationId == registration.OrganizationId
                               && r.PropertyId == registration.PropertyId, cancellationToken);

            if (!roomValid)
            {
                throw new BadRequestException("Selected preferred room is invalid for this property.");
            }

            registration.PreferredRoomId = request.PreferredRoomId.Value;

            if (request.PreferredBedId.HasValue)
            {
                var bedValid = await dbContext.Beds
                    .IgnoreQueryFilters()
                    .AnyAsync(b => b.Id == request.PreferredBedId.Value
                                   && b.OrganizationId == registration.OrganizationId
                                   && b.RoomId == request.PreferredRoomId.Value, cancellationToken);

                if (!bedValid)
                {
                    throw new BadRequestException("Selected preferred bed is invalid for the chosen room.");
                }

                registration.PreferredBedId = request.PreferredBedId.Value;
            }
        }

        var hasDocuments = await dbContext.TenantDocuments
            .IgnoreQueryFilters()
            .AnyAsync(d => d.TenantRegistrationId == registration.Id, cancellationToken);

        registration.FullName = request.FullName.Trim();
        registration.MobileNumber = request.MobileNumber.Trim();
        registration.Email = request.Email?.Trim().ToLowerInvariant();
        registration.DateOfBirth = request.DateOfBirth;
        registration.CurrentAddress = request.CurrentAddress.Trim();
        registration.PermanentAddress = request.PermanentAddress.Trim();
        registration.City = request.City.Trim();
        registration.State = request.State.Trim();
        registration.PinCode = request.PinCode.Trim();
        registration.EmergencyContactName = request.EmergencyContactName.Trim();
        registration.EmergencyContactRelationship = request.EmergencyContactRelationship.Trim();
        registration.EmergencyContactNumber = request.EmergencyContactNumber.Trim();
        registration.ExpectedJoiningDate = request.ExpectedJoiningDate;
        registration.SubmittedAtUtc = DateTime.UtcNow;
        registration.Status = hasDocuments
            ? RegistrationStatus.PendingVerification
            : RegistrationStatus.FormSubmitted;

        await auditLogService.LogAsync(
            registration.OrganizationId,
            null,
            "RegistrationFormSubmitted",
            nameof(TenantRegistration),
            registration.Id,
            new { registration.FullName, registration.MobileNumber },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<TenantRegistration> LoadActiveUnsubmittedRegistrationAsync(
        string rawToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            throw new BadRequestException("Registration token is required.");
        }

        var tokenHash = secureTokenService.HashToken(rawToken.Trim());

        var registration = await dbContext.TenantRegistrations
            .IgnoreQueryFilters()
            .Include(r => r.Property)
            .Include(r => r.PreferredRoom)
            .Include(r => r.PreferredBed)
            .FirstOrDefaultAsync(r => r.TokenHash == tokenHash, cancellationToken)
            ?? throw new NotFoundException("Invalid or unknown registration link.");

        if (registration.IsRevoked || registration.Status == RegistrationStatus.Revoked)
        {
            throw new ForbiddenException("This registration link has been revoked by the PG owner.");
        }

        if (registration.Status != RegistrationStatus.LinkGenerated)
        {
            throw new ConflictException("This registration form has already been submitted.");
        }

        if (registration.ExpiresAtUtc <= DateTime.UtcNow)
        {
            registration.Status = RegistrationStatus.Expired;
            await dbContext.SaveChangesAsync(cancellationToken);
            throw new BadRequestException("This registration link has expired. Please request a new link from the PG owner.");
        }

        return registration;
    }

    private static RegistrationStatus ResolveEffectiveStatus(TenantRegistration registration, DateTime utcNow)
    {
        if (registration.IsRevoked)
        {
            return RegistrationStatus.Revoked;
        }

        if (registration.Status == RegistrationStatus.LinkGenerated && registration.ExpiresAtUtc <= utcNow)
        {
            return RegistrationStatus.Expired;
        }

        return registration.Status;
    }
}
