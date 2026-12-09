using System.Security.Claims;
using PGManagement.Application.Common.Interfaces;

namespace PGManagement.App.Server.Services;

public sealed class HttpContextCurrentTenantService(IHttpContextAccessor httpContextAccessor)
    : ICurrentTenantService
{
    public Guid? OrganizationId
    {
        get
        {
            var raw = httpContextAccessor.HttpContext?.User.FindFirstValue("org_id");
            return Guid.TryParse(raw, out var orgId) ? orgId : null;
        }
    }

    public Guid? UserId
    {
        get
        {
            var raw = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(raw, out var userId) ? userId : null;
        }
    }

    public string? IpAddress =>
        httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
}
