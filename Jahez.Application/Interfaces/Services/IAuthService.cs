using Jahez.Application.DTOs.Auth;
using Jahez.Application.DTOs.Common;

namespace Jahez.Application.Interfaces.Services;

/// Authentication service interface
public interface IAuthService
{
    /// Admin login
    Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request);

    /// Validate JWT token
    Task<bool> ValidateTokenAsync(string token);

    /// Create default admin user (seed)
    Task<ApiResponse<bool>> CreateDefaultAdminAsync();
}