using Jahez.Domain.Enums;

namespace Jahez.Application.DTOs.Agenda;

/// <summary>
/// Agenda item DTO for API responses
/// </summary>
public class AgendaItemDto
{
    public string Id { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
    public ActivityType Type { get; set; }
    public string TypeString => Type.ToString();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DayNumber { get; set; }
    public DateTime ActivityDate { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string? Room { get; set; }
    public string? Location { get; set; }
    public List<string> SpeakerIds { get; set; } = new();
    public string? Track { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsVisible { get; set; }
    public int? Capacity { get; set; }
    public bool RequiresRegistration { get; set; }

    /// <summary>
    /// Speaker details (populated from Speaker service)
    /// </summary>
    public List<SpeakerSummaryDto>? Speakers { get; set; }

    /// <summary>
    /// Time range display (e.g., "09:00 AM - 10:30 AM")
    /// </summary>
    public string TimeRange => $"{StartTime} - {EndTime}";
}

/// <summary>
/// Lightweight speaker info for agenda
/// </summary>
public class SpeakerSummaryDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
}