using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.Common.Models;
using PGManagement.Application.DTOs.Auth;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class AuthService(
    IApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService,
    ICurrentTenantService currentTenantService,
    IAuditLogService auditLogService) : IAuthService
{
    public async Task<OperationResult<AuthResponse>> RegisterOwnerAsync(
        RegisterOwnerRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var phone = request.PhoneNumber.Trim();

        // Prevent duplicate accounts & repeated 30-day free trials via email or phone
        var existingUser = await dbContext.OwnerUsers
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => u.Email == normalizedEmail || u.PhoneNumber == phone)
            .Select(u => new { u.Email, u.PhoneNumber })
            .FirstOrDefaultAsync(cancellationToken);

        if (existingUser is not null)
        {
            var conflictDetail = existingUser.Email == normalizedEmail && existingUser.PhoneNumber == phone
                ? "An owner account with this email and mobile number already exists. Only one introductory free trial is allowed per owner."
                : existingUser.PhoneNumber == phone
                    ? "An owner account with this mobile number already exists. Only one introductory free trial is allowed per owner."
                    : "An owner account with this email address already exists. Only one introductory free trial is allowed per owner.";

            return OperationResult<AuthResponse>.Conflict(conflictDetail, "duplicate_owner_account");
        }

        var requestedPlanCode = string.IsNullOrWhiteSpace(request.PlanCode) ? "Standard" : request.PlanCode.Trim();
        var plan = await dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Code == requestedPlanCode && p.IsActive, cancellationToken)
            ?? await dbContext.SubscriptionPlans
                .Where(p => p.IsActive)
                .OrderBy(p => p.SortOrder)
                .FirstOrDefaultAsync(cancellationToken);

        if (plan is null)
        {
            return OperationResult<AuthResponse>.BadRequest("No active subscription plans are configured.");
        }

        var trialSetting = await dbContext.SystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == "DefaultTrialDays", cancellationToken);

        var trialDays = int.TryParse(trialSetting?.Value, out var configuredDays) && configuredDays > 0
            ? configuredDays
            : (plan.DefaultTrialDays > 0 ? plan.DefaultTrialDays : 30);

        var now = DateTime.UtcNow;
        var trialEnd = now.AddDays(trialDays);

        var organization = new Organization
        {
            Name = request.OrganizationName.Trim(),
            SubscriptionPlan = plan.Code,
            HasUsedIntroductoryTrial = true,
            IsActive = true
        };

        var owner = new OwnerUser
        {
            OrganizationId = organization.Id,
            Organization = organization,
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = phone,
            PasswordHash = passwordHasher.Hash(request.Password),
            Role = UserRole.Owner,
            IsActive = true,
            LastLoginAtUtc = now
        };

        var subscription = new OrganizationSubscription
        {
            OrganizationId = organization.Id,
            Organization = organization,
            SubscriptionPlanId = plan.Id,
            Status = SubscriptionStatus.Trial,
            BillingCycle = BillingCycle.Monthly,
            StartDateUtc = now,
            EndDateUtc = trialEnd,
            TrialEndsAtUtc = trialEnd,
            IsTrialUsed = true
        };

        dbContext.Organizations.Add(organization);
        dbContext.OwnerUsers.Add(owner);
        dbContext.OrganizationSubscriptions.Add(subscription);

        dbContext.OwnerNotifications.Add(new OwnerNotification
        {
            OrganizationId = organization.Id,
            NotificationType = NotificationType.System,
            DeduplicationKey = $"welcome-trial-{subscription.Id}",
            Title = $"{trialDays}-Day Free Trial Activated",
            Message = $"Welcome to PG Manager! Your {plan.Name} plan free trial is active until {trialEnd:dd MMM yyyy}.",
            IsRead = false
        });

        await auditLogService.LogAsync(
            organization.Id,
            owner.Id,
            "OwnerRegistered",
            nameof(OwnerUser),
            owner.Id,
            new { organization.Name, Plan = plan.Code, TrialDays = trialDays },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return OperationResult<AuthResponse>.Success(BuildAuthResponse(owner, organization.Name));
    }

    public async Task<OperationResult<AuthResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await dbContext.OwnerUsers
            .IgnoreQueryFilters()
            .Include(u => u.Organization)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return OperationResult<AuthResponse>.Unauthorized("Invalid email or password.");
        }

        if (!user.IsActive || !user.Organization.IsActive)
        {
            return OperationResult<AuthResponse>.Forbidden("This account or organization is currently inactive.");
        }

        user.LastLoginAtUtc = DateTime.UtcNow;

        await auditLogService.LogAsync(
            user.OrganizationId,
            user.Id,
            "OwnerLoggedIn",
            nameof(OwnerUser),
            user.Id,
            cancellationToken: cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return OperationResult<AuthResponse>.Success(BuildAuthResponse(user, user.Organization.Name));
    }

    public async Task<OwnerProfileDto> GetCurrentOwnerAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentTenantService.RequireUserId();

        var user = await dbContext.OwnerUsers
            .AsNoTracking()
            .Include(u => u.Organization)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new UnauthorizedException();

        return ToProfileDto(user, user.Organization.Name);
    }

    public async Task<OperationResult<OwnerProfileDto>> UpdateProfileAsync(
        UpdateOwnerProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var user = await dbContext.OwnerUsers
            .Include(u => u.Organization)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new UnauthorizedException();

        var newPhone = request.PhoneNumber.Trim();
        var phoneInUse = await dbContext.OwnerUsers
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Id != userId && u.PhoneNumber == newPhone, cancellationToken);

        if (phoneInUse)
        {
            return OperationResult<OwnerProfileDto>.Conflict(
                "This mobile number is already associated with another account.");
        }

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = newPhone;

        await auditLogService.LogAsync(
            orgId,
            userId,
            "OwnerProfileUpdated",
            nameof(OwnerUser),
            userId,
            cancellationToken: cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return OperationResult<OwnerProfileDto>.Success(ToProfileDto(user, user.Organization.Name));
    }

    public async Task<OperationResult<bool>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var user = await dbContext.OwnerUsers
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new UnauthorizedException();

        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            return OperationResult<bool>.BadRequest("Current password is incorrect.");
        }

        user.PasswordHash = passwordHasher.Hash(request.NewPassword);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "PasswordChanged",
            nameof(OwnerUser),
            userId,
            cancellationToken: cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return OperationResult<bool>.Success(true);
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        if (currentTenantService.OrganizationId is Guid orgId && currentTenantService.UserId is Guid userId)
        {
            await auditLogService.LogAsync(
                orgId,
                userId,
                "OwnerLoggedOut",
                nameof(OwnerUser),
                userId,
                cancellationToken: cancellationToken);

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private AuthResponse BuildAuthResponse(OwnerUser user, string organizationName)
    {
        var (token, expiresAtUtc) = jwtTokenService.GenerateToken(user);
        return new AuthResponse(token, expiresAtUtc, ToProfileDto(user, organizationName));
    }

    private static OwnerProfileDto ToProfileDto(OwnerUser user, string organizationName) =>
        new(
            user.Id,
            user.OrganizationId,
            organizationName,
            user.FullName,
            user.Email,
            user.PhoneNumber,
            user.Role.ToString());
}
