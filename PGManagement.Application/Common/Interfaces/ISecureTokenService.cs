namespace PGManagement.Application.Common.Interfaces;

public interface ISecureTokenService
{
    string GenerateUrlToken();
    string HashToken(string rawToken);
}
