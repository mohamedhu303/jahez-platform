using Jahez.Domain.Enums;

namespace Jahez.Domain.Entities;

/// Event entity
/// Contains all event information (title, description, date, location...)
public class Event : BaseEntity
{
    /// Event title
    public string Title { get; set; } = string.Empty;

    /// Event description (long text in HTML/Markdown format)
    public string Description { get; set; } = string.Empty;

    /// Event type (Online or Offline)
    public EventType Type { get; set; }

    /// Event date
    public DateTime EventDate { get; set; }

    /// Event start time (example: "10:00 AM")
    public string StartTime { get; set; } = string.Empty;

    /// Event end time (optional)
    public string? EndTime { get; set; }

    /// Event location (for Offline events only)
    public string? Location { get; set; }

    /// Meeting link (for Online events only - Zoom, Google Meet...)
    public string? MeetingLink { get; set; }

    /// Banner image URL
    public string BannerImageUrl { get; set; } = string.Empty;

    /// Event price (0 for free events)
    public decimal Price { get; set; } = 0;

    /// Event capacity (number of seats)
    public int Capacity { get; set; }

    /// Registration deadline
    public DateTime RegistrationDeadline { get; set; }

    /// Show agenda (event schedule) to public?
    public bool ShowAgenda { get; set; } = false;

    /// Show meeting link to registered users? (controlled by admin)
    public bool ShowMeeting { get; set; } = false;

    /// Is registration currently open?
    public bool RegistrationOpen { get; set; } = true;

    /// Event status (Draft, Published, Completed, Cancelled)
    public EventStatus Status { get; set; } = EventStatus.Draft;

    /// Event tags - example: ["AI", "Startup", "Tech"]
    /// Stored as JSON string in Google Sheets
    public string TagsJson { get; set; } = "[]";

    // Navigation Properties (relationships with other entities)

    /// List of registrations for this event
    /// (Won't use in Google Sheets - just for documentation)
    public ICollection<Registration>? Registrations { get; set; }

    /// List of speakers for this event
    /// (Stored as IDs in separate column)
    public string SpeakerIdsJson { get; set; } = "[]";

    // Helper Methods

    /// Is the event free?
    public bool IsFree => Price == 0;

    /// Is the event online?
    public bool IsOnline => Type == EventType.Online;

    /// Is registration closed?
    public bool IsRegistrationClosed => DateTime.UtcNow > RegistrationDeadline || !RegistrationOpen;

    /// <summary>
    /// Is this a multi-day event?
    /// </summary>
    public bool IsMultiDay { get; set; } = false;

    /// <summary>
    /// Event end date (for multi-day events)
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Number of days (calculated)
    /// </summary>
    public int DurationDays { get; set; } = 1;

    /// <summary>
    /// Agenda items for this event
    /// (Won't use in Google Sheets - stored in separate Agenda sheet)
    /// </summary>
    public ICollection<AgendaItem>? AgendaItems { get; set; }
}