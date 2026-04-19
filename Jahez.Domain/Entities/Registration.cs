using Jahez.Domain.Enums;

namespace Jahez.Domain.Entities;

/// Registration entity
/// Represents a participant's registration for an event
public class Registration : BaseEntity
{
    /// Event ID this registration belongs to
    public string EventId { get; set; } = string.Empty;

    /// Participant's first name
    public string FirstName { get; set; } = string.Empty;

    /// Participant's last name
    public string LastName { get; set; } = string.Empty;

    /// Participant's email address
    public string Email { get; set; } = string.Empty;

    /// Participant's phone number (with country code)
    public string PhoneNumber { get; set; } = string.Empty;

    /// Promo code (optional - for discounts)
    public string? PromoCode { get; set; }

    /// Selected session (for online events with multiple sessions)
    public string? SelectedSession { get; set; }

    /// Registration status (Pending, Confirmed, Paid, Attended, Cancelled)
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Pending;

    /// Payment status (for paid events)
    public bool IsPaid { get; set; } = false;

    /// Payment transaction ID (from Paymob)
    public string? PaymentTransactionId { get; set; }

    /// Registration timestamp
    public DateTime RegistrationTime { get; set; } = DateTime.UtcNow;

    /// Has the participant attended the event?
    public bool HasAttended { get; set; } = false;

    /// Check-in timestamp (when QR code was scanned)
    public DateTime? CheckInTime { get; set; }

    /// Additional notes (admin use)
    public string? Notes { get; set; }

    // Navigation Properties

    /// Related event (not used in Google Sheets - for reference only)
    public Event? Event { get; set; }

    /// Related certificate (if generated)
    public Certificate? Certificate { get; set; }

    // Helper Properties

    /// Full name of participant
    public string FullName => $"{FirstName} {LastName}";

    /// Is this a paid registration?
    public bool IsConfirmed => Status == RegistrationStatus.Confirmed || Status == RegistrationStatus.Paid;
    public string? Governorate { get; set; }
    public string? AttendeeType { get; set; }   // "Student" or "Graduate"
    public string? University { get; set; }
    public string? Faculty { get; set; }
    public string? AcademicYear { get; set; }
    public string? LinkedInUrl { get; set; }
}