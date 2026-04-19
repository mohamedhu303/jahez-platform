using Jahez.Application.DTOs.Certificate;
using Jahez.Application.DTOs.Common;

namespace Jahez.Application.Interfaces.Services;

/// <summary>
/// Service interface for Certificate operations
/// </summary>
public interface ICertificateService
{
    /// <summary>
    /// Generate certificate for attendee (admin only)
    /// </summary>
    Task<ApiResponse<CertificateDto>> GenerateCertificateAsync(string registrationId);

    /// <summary>
    /// Verify certificate by code (public)
    /// </summary>
    Task<ApiResponse<CertificateDto>> VerifyCertificateAsync(string verificationCode);

    /// <summary>
    /// Get certificate by ID
    /// </summary>
    Task<ApiResponse<CertificateDto>> GetCertificateByIdAsync(string certificateId);

    /// <summary>
    /// Get certificate by registration ID
    /// </summary>
    Task<ApiResponse<CertificateDto>> GetCertificateByRegistrationIdAsync(string registrationId);

    /// <summary>
    /// Download certificate as PDF
    /// </summary>
    Task<ApiResponse<byte[]>> DownloadCertificateAsync(string certificateId);

    /// <summary>
    /// Regenerate certificate (admin only)
    /// </summary>
    Task<ApiResponse<CertificateDto>> RegenerateCertificateAsync(string certificateId);

    /// <summary>
    /// Revoke certificate (admin only)
    /// </summary>
    Task<ApiResponse<bool>> RevokeCertificateAsync(string certificateId, string reason);

    /// <summary>
    /// Get all certificates for event (admin only)
    /// </summary>
    Task<ApiResponse<List<CertificateDto>>> GetEventCertificatesAsync(string eventId);

    /// <summary>
    /// Batch generate certificates for all attendees (admin only)
    /// </summary>
    Task<ApiResponse<int>> BatchGenerateCertificatesAsync(string eventId);

    /// Update email status for certificate
    Task UpdateEmailStatusAsync(string certificateId, string status);
}