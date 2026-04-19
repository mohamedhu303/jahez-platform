using Jahez.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Jahez.Application.DTOs.Event;

/// Request DTO for creating a new event
/// Contains validation rules
public class CreateEventRequest
{
    /// Event title (required, max 200 chars)
    [Required(ErrorMessage = "Title is required")]
    [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
    public string Title { get; set; } = string.Empty;

    /// Event description (required)
    [Required(ErrorMessage = "Description is required")]
    public string Description { get; set; } = string.Empty;

    /// Event type (Online or Offline)
    [Required(ErrorMessage = "Event type is required")]
    public EventType Type { get; set; }

    /// Event date (must be in future)
    [Required(ErrorMessage = "Event date is required")]
    public DateTime EventDate { get; set; }

    /// Start time (e.g., "10:00 AM")
    [Required(ErrorMessage = "Start time is required")]
    public string StartTime { get; set; } = string.Empty;

    /// End time (optional)
    public string? EndTime { get; set; }

    /// Location (required for offline events)
    public string? Location { get; set; }

    /// Meeting link (required for online events)
    [Url(ErrorMessage = "Meeting link must be a valid URL")]
    public string? MeetingLink { get; set; }

    /// Banner image URL
    [Required(ErrorMessage = "Banner image is required")]
    [Url(ErrorMessage = "Banner image must be a valid URL")]
    public string BannerImageUrl { get; set; } = string.Empty;

    /// Event price (0 or greater)
    [Range(0, double.MaxValue, ErrorMessage = "Price must be 0 or greater")]
    public decimal Price { get; set; } = 0;

    /// Event capacity (must be greater than 0)
    [Range(1, int.MaxValue, ErrorMessage = "Capacity must be at least 1")]
    public int Capacity { get; set; }

    /// Registration deadline
    [Required(ErrorMessage = "Registration deadline is required")]
    public DateTime RegistrationDeadline { get; set; }

    /// Show agenda to public?
    public bool ShowAgenda { get; set; } = false;

    /// Show meeting link to registered users?
    public bool ShowMeeting { get; set; } = false;

    /// Is registration open?
    public bool RegistrationOpen { get; set; } = true;

    /// Event tags
    public List<string> Tags { get; set; } = new();

    /// Speaker IDs
    public List<string> SpeakerIds { get; set; } = new();

    public bool IsMultiDay { get; set; } = false;
    public DateTime? EndDate { get; set; }
    public int DurationDays { get; set; } = 1;
}