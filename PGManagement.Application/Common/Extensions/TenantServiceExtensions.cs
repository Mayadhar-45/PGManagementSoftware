using PGManagement.Application.Common.Interfaces;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Common.Extensions;

public static class TenantServiceExtensions
{
    public static Guid RequireOrganizationId(this ICurrentTenantService tenantService) =>
        tenantService.OrganizationId ?? throw new UnauthorizedException();

    public static Guid RequireUserId(this ICurrentTenantService tenantService) =>
        tenantService.UserId ?? throw new UnauthorizedException();
}
