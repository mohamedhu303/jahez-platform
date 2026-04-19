using Jahez.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Jahez.Application.DTOs.Event;

/// Request DTO for updating an existing event
/// All fields are optional (partial update)
public class UpdateEventRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public EventType? Type { get; set; }
    public DateTime? EventDate { get; set; }
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public string? Location { get; set; }
    public string? MeetingLink { get; set; }
    public string? BannerImageUrl { get; set; }
    public decimal? Price { get; set; }
    public int? Capacity { get; set; }
    public DateTime? RegistrationDeadline { get; set; }
    public bool? ShowAgenda { get; set; }
    public bool? ShowMeeting { get; set; }
    public bool? RegistrationOpen { get; set; }
    public EventStatus? Status { get; set; }
    public List<string>? Tags { get; set; }
    public List<string>? SpeakerIds { get; set; }
    public bool? IsMultiDay { get; set; }
    public DateTime? EndDate { get; set; }
    public int? DurationDays { get; set; }
}