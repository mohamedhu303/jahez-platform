namespace Jahez.Domain.Entities;

/// Certificate entity
/// Represents a digital certificate issued to event attendees
/// </summary>
public class Certificate : BaseEntity
{

    /// Registration ID this certificate belongs to
    public string RegistrationId { get; set; } = string.Empty;


    /// Event ID

    public string EventId { get; set; } = string.Empty;


    /// Attendee's full name (from registration)

    public string AttendeeName { get; set; } = string.Empty;


    /// Event title (cached for performance)

    public string EventTitle { get; set; } = string.Empty;


    /// Event date (cached)

    public DateTime EventDate { get; set; }


    /// Unique verification code (for QR code)
    /// Format: CERT-{EventId}-{RegistrationId}-{RandomHash}
    public string VerificationCode { get; set; } = string.Empty;


    /// Certificate generation timestamp
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;


    /// Download count (how many times downloaded)
    public int DownloadCount { get; set; } = 0;


    /// Verification count (how many times verified)
    public int VerificationCount { get; set; } = 0;


    /// Last download timestamp
    public DateTime? LastDownloadedAt { get; set; }


    /// Last verification timestamp
    public DateTime? LastVerifiedAt { get; set; }


    /// Is certificate revoked/invalidated?
    public bool IsRevoked { get; set; } = false;


    /// Revocation reason (if revoked)
    public string? RevocationReason { get; set; }

    // Navigation Properties


    /// Related registration
    public Registration? Registration { get; set; }


    /// Related event
    public Event? Event { get; set; }

    // Helper Methods


    /// Generate verification code
    public void GenerateVerificationCode()
    {
        var hash = Guid.NewGuid().ToString("N")[..8].ToUpper();
        VerificationCode = $"CERT-{EventId[..8]}-{RegistrationId[..8]}-{hash}";
    }


    /// Record download
    public void RecordDownload()
    {
        DownloadCount++;
        LastDownloadedAt = DateTime.UtcNow;
    }


    /// Record verification/// Email sent timestamp
    public DateTime? EmailSentAt { get; set; }

    /// Email send status
    public string EmailStatus { get; set; } = "None"; // None | Sent | Failed

    // Helper Methods

    /// Record email sent
    public void RecordEmailSent()
    {
        EmailSentAt = DateTime.UtcNow;
        EmailStatus = "Sent";
        UpdatedAt = DateTime.UtcNow;
    }

    /// Record email failed
    public void RecordEmailFailed()
    {
        EmailStatus = "Failed";
        UpdatedAt = DateTime.UtcNow;
    }
    public void RecordVerification()
    {
        VerificationCount++;
        LastVerifiedAt = DateTime.UtcNow;
    }
}