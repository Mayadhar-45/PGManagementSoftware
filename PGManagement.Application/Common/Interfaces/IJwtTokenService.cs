using PGManagement.Domain.Entities;

namespace PGManagement.Application.Common.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(OwnerUser user);
}
