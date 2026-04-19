using Jahez.Domain.Enums;

namespace Jahez.Domain.Entities;

/// <summary>
/// Agenda item entity
/// Represents a session/activity in event schedule
/// </summary>
public class AgendaItem : BaseEntity
{
    /// <summary>
    /// Event ID this agenda item belongs to
    /// </summary>
    public string EventId { get; set; } = string.Empty;

    /// <summary>
    /// Activity type (Talk, Workshop, Panel, Networking, Break, etc.)
    /// </summary>
    public ActivityType Type { get; set; }

    /// <summary>
    /// Activity title
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Activity description
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Day number (for multi-day events)
    /// Day 1, Day 2, etc.
    /// </summary>
    public int DayNumber { get; set; } = 1;

    /// <summary>
    /// Date of this activity (for multi-day events)
    /// </summary>
    public DateTime ActivityDate { get; set; }

    /// <summary>
    /// Start time (e.g., "09:00 AM")
    /// </summary>
    public string StartTime { get; set; } = string.Empty;

    /// <summary>
    /// End time (e.g., "10:30 AM")
    /// </summary>
    public string EndTime { get; set; } = string.Empty;

    /// <summary>
    /// Duration in minutes (calculated)
    /// </summary>
    public int DurationMinutes { get; set; }

    /// <summary>
    /// Room/Hall name (for offline events)
    /// Example: "Main Hall", "Workshop Room A"
    /// </summary>
    public string? Room { get; set; }

    /// <summary>
    /// Floor/Building (optional)
    /// </summary>
    public string? Location { get; set; }

    /// <summary>
    /// Speaker IDs for this activity (stored as JSON array)
    /// Multiple speakers can present same session
    /// </summary>
    public string SpeakerIdsJson { get; set; } = "[]";

    /// <summary>
    /// Track/Category (e.g., "AI", "Startup", "Technical")
    /// For multi-track events
    /// </summary>
    public string? Track { get; set; }

    /// <summary>
    /// Display order (for sorting)
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Is this activity visible to attendees?
    /// </summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>
    /// Capacity for this specific session (optional)
    /// For workshops with limited seats
    /// </summary>
    public int? Capacity { get; set; }

    /// <summary>
    /// Registration required for this session?
    /// </summary>
    public bool RequiresRegistration { get; set; } = false;

    /// <summary>
    /// Additional notes (for admins)
    /// </summary>
    public string? Notes { get; set; }

    // Navigation Properties

    /// <summary>
    /// Related event
    /// </summary>
    public Event? Event { get; set; }

    // Helper Properties

    /// <summary>
    /// Get speaker IDs as list
    /// </summary>
    public List<string> GetSpeakerIds()
    {
        return System.Text.Json.JsonSerializer.Deserialize<List<string>>(SpeakerIdsJson) ?? new List<string>();
    }

    /// <summary>
    /// Set speaker IDs from list
    /// </summary>
    public void SetSpeakerIds(List<string> speakerIds)
    {
        SpeakerIdsJson = System.Text.Json.JsonSerializer.Serialize(speakerIds);
    }
}