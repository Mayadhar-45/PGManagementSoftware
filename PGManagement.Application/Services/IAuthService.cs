using PGManagement.Application.Common.Models;
using PGManagement.Application.DTOs.Auth;

namespace PGManagement.Application.Services;

public interface IAuthService
{
    Task<OperationResult<AuthResponse>> RegisterOwnerAsync(RegisterOwnerRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<OwnerProfileDto> GetCurrentOwnerAsync(CancellationToken cancellationToken = default);
    Task<OperationResult<OwnerProfileDto>> UpdateProfileAsync(UpdateOwnerProfileRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<bool>> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task LogoutAsync(CancellationToken cancellationToken = default);
}
