using System.ComponentModel.DataAnnotations;

namespace Jahez.Application.DTOs.Registration;

/// <summary>
/// Request DTO for creating a new registration
/// This is what frontend sends when user registers
/// </summary>
public class CreateRegistrationRequest
{
    /// <summary>
    /// Event ID to register for
    /// </summary>
    [Required(ErrorMessage = "Event ID is required")]
    public string EventId { get; set; } = string.Empty;

    /// <summary>
    /// First name
    /// </summary>
    [Required(ErrorMessage = "First name is required")]
    [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters")]
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Last name
    /// </summary>
    [Required(ErrorMessage = "Last name is required")]
    [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters")]
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Email address
    /// </summary>
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;

    /// Phone number with country code
    [Required(ErrorMessage = "Phone number is required")]
    [Phone(ErrorMessage = "Invalid phone number format")]
    public string PhoneNumber { get; set; } = string.Empty;

    /// Promo code (optional)
    public string? PromoCode { get; set; }

    /// Selected session (for online events with multiple sessions)
    public string? SelectedSession { get; set; }

    [Required]
    public string Governorate { get; set; } = string.Empty;

    [Required]
    public string AttendeeType { get; set; } = string.Empty; // "Student" or "Graduate"

    [Required]
    public string University { get; set; } = string.Empty;

    [Required]
    public string Faculty { get; set; } = string.Empty;

    public string? AcademicYear { get; set; }  // Required if Student

    public string? LinkedInUrl { get; set; }

    /// Terms and conditions acceptance
    [Range(typeof(bool), "true", "true", ErrorMessage = "You must accept terms and conditions")]
    public bool AcceptTerms { get; set; }

}