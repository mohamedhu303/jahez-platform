using Jahez.Application.DTOs.Agenda;
using Jahez.Domain.Enums;

namespace Jahez.Application.DTOs.Event;

/// <summary>
/// Event DTO for API responses
/// Represents event data sent to frontend
/// </summary>
public class EventDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public EventType Type { get; set; }
    public string TypeString => Type.ToString(); // For frontend display
    public DateTime EventDate { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string? EndTime { get; set; }
    public string? Location { get; set; }
    public string? MeetingLink { get; set; }
    public string BannerImageUrl { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Capacity { get; set; }
    public DateTime RegistrationDeadline { get; set; }
    public bool ShowAgenda { get; set; }
    public bool ShowMeeting { get; set; }
    public bool RegistrationOpen { get; set; }
    public EventStatus Status { get; set; }
    public string StatusString => Status.ToString(); // For frontend display

    /// Event tags (parsed from JSON)
    public List<string> Tags { get; set; } = new();

    /// Speaker IDs (parsed from JSON)
    public List<string> SpeakerIds { get; set; } = new();

    /// Number of current registrations
    public int RegisteredCount { get; set; }

    /// Available spots remaining
    public int AvailableSpots => Capacity - RegisteredCount;

    /// Is event full?
    public bool IsFull => RegisteredCount >= Capacity;

    /// Is event free?
    public bool IsFree => Price == 0;

    /// Is registration closed?
    public bool IsRegistrationClosed => DateTime.UtcNow > RegistrationDeadline || !RegistrationOpen || IsFull;

    /// Days until event
    public int DaysUntilEvent => (EventDate.Date - DateTime.UtcNow.Date).Days;

    /// Is multi-day event?
    public bool IsMultiDay { get; set; }

    /// Event end date (for multi-day events)
    public DateTime? EndDate { get; set; }

    /// Number of days
    public int DurationDays { get; set; }

    /// Agenda items (optional - loaded on demand)
    public Dictionary<int, List<AgendaItemDto>>? Agenda { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}