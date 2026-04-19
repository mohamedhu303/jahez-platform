namespace Jahez.Application.DTOs.Certificate;

/// <summary>
/// Certificate DTO for API responses
/// </summary>
public class CertificateDto
{
    public string Id { get; set; } = string.Empty;
    public string RegistrationId { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
    public string AttendeeName { get; set; } = string.Empty;
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string VerificationCode { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public int DownloadCount { get; set; }
    public int VerificationCount { get; set; }
    public DateTime? LastDownloadedAt { get; set; }
    public DateTime? LastVerifiedAt { get; set; }
    public bool IsRevoked { get; set; }
    public string? RevocationReason { get; set; }
    public string EmailStatus { get; set; } = "None";
    public DateTime? EmailSentAt { get; set; }

    /// <summary>
    /// Verification URL (for QR code)
    /// </summary>
    public string VerificationUrl { get; set; } = string.Empty;
}