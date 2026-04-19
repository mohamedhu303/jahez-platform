using Jahez.Domain.Enums;

namespace Jahez.Application.DTOs.Registration;

/// Registration DTO for API responses
public class RegistrationDto
{
    public string Id { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? PromoCode { get; set; }
    public string? SelectedSession { get; set; }
    public RegistrationStatus Status { get; set; }
    public string StatusString => Status.ToString();
    public bool IsPaid { get; set; }
    public string? PaymentTransactionId { get; set; }
    public DateTime RegistrationTime { get; set; }
    public bool HasAttended { get; set; }
    public DateTime? CheckInTime { get; set; }
    public string? Notes { get; set; }

    /// Event details (optional - for detailed view)
    public string? EventTitle { get; set; }
    public DateTime? EventDate { get; set; }

    /// Certificate ID (if generated)
    public string? CertificateId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? Governorate { get; set; }
    public string? AttendeeType { get; set; }
    public string? University { get; set; }
    public string? Faculty { get; set; }
    public string? AcademicYear { get; set; }
    public string? LinkedInUrl { get; set; }
}