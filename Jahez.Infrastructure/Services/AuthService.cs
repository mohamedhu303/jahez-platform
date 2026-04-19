using BCrypt.Net;
using Jahez.Application.DTOs.Auth;
using Jahez.Application.DTOs.Common;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Entities;
using Jahez.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Jahez.Infrastructure.Services;

/// <summary>
/// Secure authentication service implementation
/// Production-ready with BCrypt and Google Sheets
/// </summary>
public class AuthService : IAuthService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly IConfiguration _configuration;
    private readonly GoogleSheetsConfig _config;
    private readonly string _sheetName = "Admins";

    public AuthService(
        IGoogleSheetsService sheetsService,
        IConfiguration configuration,
        IOptions<GoogleSheetsConfig> config)
    {
        _sheetsService = sheetsService;
        _configuration = configuration;
        _config = config.Value;
    }

    /// <summary>
    /// Admin login with BCrypt password verification
    /// </summary>
    public async Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request)
    {
        try
        {
            // Read admins from Google Sheets
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);

            if (rows.Count <= 1) // No data rows (only header)
            {
                return ApiResponse<LoginResponse>.ErrorResponse(
                    "No admin users found. Please run seed endpoint first.",
                    404
                );
            }

            var dataRows = rows.Skip(1).ToList();

            // Find admin by username (case-insensitive)
            Admin? admin = null;
            int adminRowIndex = -1;

            for (int i = 0; i < dataRows.Count; i++)
            {
                var row = dataRows[i];
                if (row.Count > 1 &&
                    row[1].ToString()?.Equals(request.Username, StringComparison.OrdinalIgnoreCase) == true)
                {
                    adminRowIndex = i + 2; // +1 for header, +1 for 1-based index
                    admin = MapFromSheetRow(row);
                    break;
                }
            }

            // Validate admin exists
            if (admin == null)
            {
                return ApiResponse<LoginResponse>.ErrorResponse(
                    "Invalid username or password",
                    401
                );
            }

            // Verify password with BCrypt
            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, admin.PasswordHash);

            if (!isPasswordValid)
            {
                return ApiResponse<LoginResponse>.ErrorResponse(
                    "Invalid username or password",
                    401
                );
            }

            // Check if account is active
            if (!admin.IsActive)
            {
                return ApiResponse<LoginResponse>.ErrorResponse(
                    "Account is disabled. Contact administrator.",
                    403
                );
            }

            // Update last login timestamp
            admin.LastLogin = DateTime.UtcNow;
            await UpdateLastLoginAsync(adminRowIndex, admin);

            // Generate JWT token
            var token = GenerateJwtToken(admin);
            var expiryHours = int.Parse(_configuration["Jwt:ExpiryHours"] ?? "24");
            var expiresAt = DateTime.UtcNow.AddHours(expiryHours);

            var response = new LoginResponse
            {
                Token = token,
                Username = admin.Username,
                Email = admin.Email,
                FullName = admin.FullName,
                ExpiresAt = expiresAt
            };

            return ApiResponse<LoginResponse>.SuccessResponse(
                response,
                "Login successful"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<LoginResponse>.ErrorResponse(
                $"Login error: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Validate JWT token
    /// </summary>
    public async Task<bool> ValidateTokenAsync(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var secret = _configuration["Jwt:Secret"];

            if (string.IsNullOrEmpty(secret))
            {
                throw new Exception("JWT Secret not configured");
            }

            var key = Encoding.ASCII.GetBytes(secret);

            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = _configuration["Jwt:Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out SecurityToken validatedToken);

            return await Task.FromResult(true);
        }
        catch
        {
            return await Task.FromResult(false);
        }
    }

    /// <summary>
    /// Create default admin user (SECURE - only for initial setup)
    /// </summary>
    public async Task<ApiResponse<bool>> CreateDefaultAdminAsync()
    {
        try
        {
            // Check if Admins sheet exists and has data
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            if (dataRows.Any(row => row.Count > 0 && !string.IsNullOrEmpty(row[0].ToString())))
            {
                return ApiResponse<bool>.ErrorResponse(
                    "Admin user already exists. Cannot create duplicate.",
                    400
                );
            }

            // Get admin credentials from environment variables (SECURE)
            var adminEmail = _configuration["DefaultAdmin:Email"];
            var adminPassword = _configuration["DefaultAdmin:Password"];

            if (string.IsNullOrEmpty(adminEmail) || string.IsNullOrEmpty(adminPassword))
            {
                return ApiResponse<bool>.ErrorResponse(
                    "Default admin credentials not configured in appsettings.json",
                    500
                );
            }

            // Create secure admin with BCrypt hashed password
            var admin = new Admin
            {
                Id = Guid.NewGuid().ToString(),
                Username = "admin",
                Email = adminEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                FullName = "System Administrator",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastLogin = null
            };

            // Map to sheet row
            var row = MapToSheetRow(admin);

            // Append to Google Sheets
            var success = await _sheetsService.AppendRowAsync(_sheetName, row);

            if (!success)
            {
                return ApiResponse<bool>.ErrorResponse(
                    "Failed to create admin user in Google Sheets",
                    500
                );
            }

            return ApiResponse<bool>.SuccessResponse(
                true,
                $"Default admin created successfully. Email: {adminEmail}"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error creating admin: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Generate secure JWT token
    /// </summary>
    private string GenerateJwtToken(Admin admin)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var secret = _configuration["Jwt:Secret"];

        if (string.IsNullOrEmpty(secret) || secret.Length < 32)
        {
            throw new Exception("JWT Secret must be at least 32 characters long");
        }

        var key = Encoding.ASCII.GetBytes(secret);
        var expiryHours = int.Parse(_configuration["Jwt:ExpiryHours"] ?? "24");

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, admin.Id),
                new Claim(ClaimTypes.Name, admin.Username),
                new Claim(ClaimTypes.Email, admin.Email),
                new Claim("FullName", admin.FullName),
                new Claim(ClaimTypes.Role, "Admin") // For future role-based auth
            }),
            Expires = DateTime.UtcNow.AddHours(expiryHours),
            Issuer = _configuration["Jwt:Issuer"],
            Audience = _configuration["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature
            )
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    /// <summary>
    /// Update last login timestamp in Google Sheets
    /// </summary>
    private async Task UpdateLastLoginAsync(int rowIndex, Admin admin)
    {
        try
        {
            var updatedRow = MapToSheetRow(admin);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);
        }
        catch
        {
            // Silent fail - login should succeed even if timestamp update fails
        }
    }

    /// <summary>
    /// Map Admin to Google Sheets row
    /// </summary>
    private List<object> MapToSheetRow(Admin admin)
    {
        return new List<object>
        {
            admin.Id,
            admin.Username,
            admin.Email,
            admin.PasswordHash,
            admin.FullName,
            admin.IsActive,
            admin.LastLogin?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
            admin.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
            admin.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""
        };
    }

    /// <summary>
    /// Map Google Sheets row to Admin
    /// </summary>
    private Admin MapFromSheetRow(List<object> row)
    {
        return new Admin
        {
            Id = row.Count > 0 ? row[0].ToString() ?? "" : "",
            Username = row.Count > 1 ? row[1].ToString() ?? "" : "",
            Email = row.Count > 2 ? row[2].ToString() ?? "" : "",
            PasswordHash = row.Count > 3 ? row[3].ToString() ?? "" : "",
            FullName = row.Count > 4 ? row[4].ToString() ?? "" : "",
            IsActive = row.Count > 5 ? bool.Parse(row[5].ToString() ?? "true") : true,
            LastLogin = row.Count > 6 && !string.IsNullOrEmpty(row[6].ToString())
                ? DateTime.Parse(row[6].ToString()!)
                : null,
            CreatedAt = row.Count > 7 && !string.IsNullOrEmpty(row[7].ToString())
                ? DateTime.Parse(row[7].ToString()!)
                : DateTime.UtcNow,
            UpdatedAt = row.Count > 8 && !string.IsNullOrEmpty(row[8].ToString())
                ? DateTime.Parse(row[8].ToString()!)
                : null
        };
    }
}