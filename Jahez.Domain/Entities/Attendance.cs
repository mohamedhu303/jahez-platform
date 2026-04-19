namespace Jahez.Domain.Entities;

/// Attendance entity
/// Tracks event attendance via QR check-in
public class Attendance : BaseEntity
{
    /// Registration ID
    public string RegistrationId { get; set; } = string.Empty;


    /// Event ID
    public string EventId { get; set; } = string.Empty;


    /// Check-in timestamp
    public DateTime CheckInTime { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Check-in method (QR, Manual, etc.)
    public string CheckInMethod { get; set; } = "QR";


    /// Admin who performed manual check-in (if applicable)
    public string? CheckedInBy { get; set; }


    /// Check-in location (optional - can be from device GPS)
    public string? CheckInLocation { get; set; }


    /// Device information (browser, OS, etc.)
    public string? DeviceInfo { get; set; }


    /// IP address of check-in device
    public string? IpAddress { get; set; }


    /// Additional notes
    public string? Notes { get; set; }


    /// Is this a valid check-in? (can be marked false if duplicate/fraud)
    public bool IsValid { get; set; } = true;

    // Navigation Properties


    /// Related registration
    public Registration? Registration { get; set; }


    /// Related event
    public Event? Event { get; set; }
}