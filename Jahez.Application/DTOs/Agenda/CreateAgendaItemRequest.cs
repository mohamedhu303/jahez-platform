// Jahez.Application/DTOs/Agenda/CreateAgendaItemRequest.cs

public class CreateAgendaItemRequest
{
    public string EventId { get; set; } = string.Empty;
    public int Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DayNumber { get; set; } = 1;
    public DateTime ActivityDate { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string? EndTime { get; set; }

    public int DurationMinutes { get; set; } = 30;
    public string? Room { get; set; }
    public string? Location { get; set; }
    public string? Track { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsVisible { get; set; } = true;
    public int Capacity { get; set; }
    public bool RequiresRegistration { get; set; }
    public List<string> SpeakerIds { get; set; } = new();
    public string? Notes { get; set; }
}