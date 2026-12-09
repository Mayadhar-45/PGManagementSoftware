using System.Security.Cryptography;
using System.Text;
using PGManagement.Application.Common.Interfaces;

namespace PGManagement.Infrastructure.Security;

public sealed class SecureTokenService : ISecureTokenService
{
    public string GenerateUrlToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string HashToken(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hashBytes);
    }
}
