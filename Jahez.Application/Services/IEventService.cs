using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Event;
using Jahez.Application.DTOs.Notification;
using Jahez.Domain.Enums;

namespace Jahez.Application.Interfaces.Services;

/// <summary>
/// Service interface for Event operations
/// Defines all event-related business logic
/// </summary>
public interface IEventService
{
    /// <summary>
    /// Get all published events (for public view)
    /// </summary>
    Task<ApiResponse<PaginatedResult<EventDto>>> GetPublishedEventsAsync(
        int pageNumber = 1,
        int pageSize = 10,
        EventType? type = null,
        string? searchTerm = null);

    /// <summary>
    /// Get all events (admin view - includes drafts)
    /// </summary>
    Task<ApiResponse<PaginatedResult<EventDto>>> GetAllEventsAsync(
        int pageNumber = 1,
        int pageSize = 10,
        EventStatus? status = null);

    /// <summary>
    /// Get event by ID
    /// </summary>
    Task<ApiResponse<EventDto>> GetEventByIdAsync(string eventId);

    /// <summary>
    /// Create new event
    /// </summary>
    Task<ApiResponse<EventDto>> CreateEventAsync(CreateEventRequest request);

    /// <summary>
    /// Update existing event
    /// </summary>
    Task<ApiResponse<EventDto>> UpdateEventAsync(string eventId, UpdateEventRequest request);

    /// <summary>
    /// Delete event
    /// </summary>
    Task<ApiResponse<bool>> DeleteEventAsync(string eventId);

    /// <summary>
    /// Toggle registration open/closed
    /// </summary>
    Task<ApiResponse<bool>> ToggleRegistrationAsync(string eventId);

    /// <summary>
    /// Toggle meeting link visibility
    /// </summary>
    Task<ApiResponse<bool>> ToggleMeetingVisibilityAsync(string eventId);

    /// <summary>
    /// Change event status (Draft, Published, Completed, Cancelled)
    /// </summary>
    Task<ApiResponse<EventDto>> ChangeEventStatusAsync(string eventId, EventStatus newStatus);

    /// <summary>
    /// Get upcoming events (for homepage)
    /// </summary>
    Task<ApiResponse<List<EventDto>>> GetUpcomingEventsAsync(int count = 6);

    /// <summary>
    /// Get event statistics (for admin dashboard)
    /// </summary>
    Task<ApiResponse<EventStatisticsDto>> GetEventStatisticsAsync(string eventId);

    /// <summary>
    /// Send certificate emails to all attendees of an event
    /// </summary>
    Task<ApiResponse<NotificationResultDto>> SendAllCertificateEmailsAsync(string eventId);
}

/// <summary>
/// Event statistics DTO
/// </summary>
public class EventStatisticsDto
{
    public string EventId { get; set; } = string.Empty;
    public string EventTitle { get; set; } = string.Empty;
    public int TotalRegistrations { get; set; }
    public int ConfirmedRegistrations { get; set; }
    public int PaidRegistrations { get; set; }
    public int AttendedCount { get; set; }
    public int CancelledCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public int AvailableSpots { get; set; }
    public double AttendanceRate { get; set; }
    public int DaysUntilEvent { get; set; }
}