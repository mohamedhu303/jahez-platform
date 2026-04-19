using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Event;
using Jahez.Application.DTOs.Notification;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Entities;
using Jahez.Domain.Enums;
using Jahez.Infrastructure.Configuration;
using Jahez.Infrastructure.Mappers;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Jahez.Infrastructure.Services;

/// <summary>
/// Event service implementation
/// Handles all event-related business logic with Google Sheets
/// </summary>
public class EventService : IEventService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly GoogleSheetsConfig _config;
    private readonly string _sheetName;
    private readonly IEmailService _emailService; // ✅ تمت الإضافة

    public EventService(
        IGoogleSheetsService sheetsService,
        IOptions<GoogleSheetsConfig> config,
        IEmailService emailService) // ✅ تمت الإضافة
    {
        _sheetsService = sheetsService;
        _config = config.Value;
        _sheetName = _config.Sheets.Events;
        _emailService = emailService; // ✅ تمت الإضافة
    }

    /// <summary>
    /// Get all published events (for public view)
    /// </summary>
    public async Task<ApiResponse<PaginatedResult<EventDto>>> GetPublishedEventsAsync(
        int pageNumber = 1,
        int pageSize = 10,
        EventType? type = null,
        string? searchTerm = null)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var events = dataRows
                .Select(EventMapper.FromSheetRow)
                .Where(e => e.Status == EventStatus.Published)
                .ToList();

            if (type.HasValue)
                events = events.Where(e => e.Type == type.Value).ToList();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var search = searchTerm.ToLower();
                events = events.Where(e =>
                    e.Title.ToLower().Contains(search) ||
                    e.Description.ToLower().Contains(search)
                ).ToList();
            }

            events = events.OrderByDescending(e => e.EventDate).ToList();

            var totalCount = events.Count;
            var paginatedEvents = events
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var eventDtos = paginatedEvents.Select(MapToDto).ToList();

            var result = PaginatedResult<EventDto>.Create(
                eventDtos, pageNumber, pageSize, totalCount
            );

            return ApiResponse<PaginatedResult<EventDto>>.SuccessResponse(
                result, "Events retrieved successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResult<EventDto>>.ErrorResponse(
                $"Error retrieving events: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Get all events (admin view - includes drafts)
    /// </summary>
    public async Task<ApiResponse<PaginatedResult<EventDto>>> GetAllEventsAsync(
        int pageNumber = 1,
        int pageSize = 10,
        EventStatus? status = null)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var events = dataRows.Select(EventMapper.FromSheetRow).ToList();

            if (status.HasValue)
                events = events.Where(e => e.Status == status.Value).ToList();

            events = events.OrderByDescending(e => e.CreatedAt).ToList();

            var totalCount = events.Count;
            var paginatedEvents = events
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var eventDtos = paginatedEvents.Select(MapToDto).ToList();

            var result = PaginatedResult<EventDto>.Create(
                eventDtos, pageNumber, pageSize, totalCount
            );

            return ApiResponse<PaginatedResult<EventDto>>.SuccessResponse(
                result, "All events retrieved successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResult<EventDto>>.ErrorResponse(
                $"Error retrieving events: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Get event by ID
    /// </summary>
    public async Task<ApiResponse<EventDto>> GetEventByIdAsync(string eventId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, eventId);

            if (rowIndex == -1)
                return ApiResponse<EventDto>.ErrorResponse("Event not found", 404);

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);

            if (row == null)
                return ApiResponse<EventDto>.ErrorResponse("Event not found", 404);

            var eventEntity = EventMapper.FromSheetRow(row);
            var eventDto = MapToDto(eventEntity);

            return ApiResponse<EventDto>.SuccessResponse(
                eventDto, "Event retrieved successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<EventDto>.ErrorResponse(
                $"Error retrieving event: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Create new event
    /// </summary>
    public async Task<ApiResponse<EventDto>> CreateEventAsync(CreateEventRequest request)
    {
        try
        {
            if (request.Type == EventType.Offline && string.IsNullOrEmpty(request.Location))
            {
                return ApiResponse<EventDto>.ErrorResponse(
                    "Location is required for offline events", 400
                );
            }

            var eventEntity = new Event
            {
                Id = Guid.NewGuid().ToString(),
                Title = request.Title,
                Description = request.Description,
                Type = request.Type,
                EventDate = request.EventDate,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Location = request.Location,
                MeetingLink = request.MeetingLink,
                BannerImageUrl = request.BannerImageUrl,
                Price = request.Price,
                Capacity = request.Capacity,
                RegistrationDeadline = request.RegistrationDeadline,
                ShowAgenda = request.ShowAgenda,
                ShowMeeting = request.ShowMeeting,
                RegistrationOpen = request.RegistrationOpen,
                Status = EventStatus.Draft,
                TagsJson = JsonSerializer.Serialize(request.Tags),
                SpeakerIdsJson = JsonSerializer.Serialize(request.SpeakerIds),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = null,
                IsMultiDay = request.IsMultiDay,
                EndDate = request.IsMultiDay ? request.EndDate : null,
                DurationDays = request.IsMultiDay ? request.DurationDays : 1
            };

            var row = EventMapper.ToSheetRow(eventEntity);
            var success = await _sheetsService.AppendRowAsync(_sheetName, row);

            if (!success)
                return ApiResponse<EventDto>.ErrorResponse("Failed to create event", 500);

            var eventDto = MapToDto(eventEntity);

            return ApiResponse<EventDto>.SuccessResponse(
                eventDto, "Event created successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<EventDto>.ErrorResponse(
                $"Error creating event: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Update existing event
    /// </summary>
    public async Task<ApiResponse<EventDto>> UpdateEventAsync(
        string eventId,
        UpdateEventRequest request)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, eventId);

            if (rowIndex == -1)
                return ApiResponse<EventDto>.ErrorResponse("Event not found", 404);

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var eventEntity = EventMapper.FromSheetRow(row!);

            if (!string.IsNullOrEmpty(request.Title)) eventEntity.Title = request.Title;
            if (!string.IsNullOrEmpty(request.Description)) eventEntity.Description = request.Description;
            if (request.Type.HasValue) eventEntity.Type = request.Type.Value;
            if (request.EventDate.HasValue) eventEntity.EventDate = request.EventDate.Value;
            if (!string.IsNullOrEmpty(request.StartTime)) eventEntity.StartTime = request.StartTime;
            if (request.EndTime != null) eventEntity.EndTime = request.EndTime;
            if (request.Location != null) eventEntity.Location = request.Location;
            if (request.MeetingLink != null) eventEntity.MeetingLink = request.MeetingLink;
            if (!string.IsNullOrEmpty(request.BannerImageUrl)) eventEntity.BannerImageUrl = request.BannerImageUrl;
            if (request.Price.HasValue) eventEntity.Price = request.Price.Value;
            if (request.Capacity.HasValue) eventEntity.Capacity = request.Capacity.Value;
            if (request.RegistrationDeadline.HasValue) eventEntity.RegistrationDeadline = request.RegistrationDeadline.Value;
            if (request.ShowAgenda.HasValue) eventEntity.ShowAgenda = request.ShowAgenda.Value;
            if (request.ShowMeeting.HasValue) eventEntity.ShowMeeting = request.ShowMeeting.Value;
            if (request.RegistrationOpen.HasValue) eventEntity.RegistrationOpen = request.RegistrationOpen.Value;
            if (request.Status.HasValue) eventEntity.Status = request.Status.Value;
            if (request.Tags != null) eventEntity.TagsJson = JsonSerializer.Serialize(request.Tags);
            if (request.SpeakerIds != null) eventEntity.SpeakerIdsJson = JsonSerializer.Serialize(request.SpeakerIds);
            if (request.IsMultiDay.HasValue)
                eventEntity.IsMultiDay = request.IsMultiDay.Value;

            if (request.EndDate.HasValue)
                eventEntity.EndDate = request.IsMultiDay == true ? request.EndDate : null;
            else if (request.IsMultiDay == false)
                eventEntity.EndDate = null;

            if (request.DurationDays.HasValue)
                eventEntity.DurationDays = request.IsMultiDay == true
                    ? request.DurationDays.Value : 1;

            eventEntity.UpdatedAt = DateTime.UtcNow;

            var updatedRow = EventMapper.ToSheetRow(eventEntity);
            var success = await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);

            if (!success)
                return ApiResponse<EventDto>.ErrorResponse("Failed to update event", 500);

            var eventDto = MapToDto(eventEntity);

            return ApiResponse<EventDto>.SuccessResponse(
                eventDto, "Event updated successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<EventDto>.ErrorResponse(
                $"Error updating event: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Delete event
    /// </summary>
    public async Task<ApiResponse<bool>> DeleteEventAsync(string eventId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, eventId);

            if (rowIndex == -1)
                return ApiResponse<bool>.ErrorResponse("Event not found", 404);

            var success = await _sheetsService.DeleteRowAsync(_sheetName, rowIndex);

            if (!success)
                return ApiResponse<bool>.ErrorResponse("Failed to delete event", 500);

            return ApiResponse<bool>.SuccessResponse(true, "Event deleted successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error deleting event: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Toggle registration open/closed
    /// </summary>
    public async Task<ApiResponse<bool>> ToggleRegistrationAsync(string eventId)
    {
        try
        {
            var eventResponse = await GetEventByIdAsync(eventId);

            if (!eventResponse.Success)
                return ApiResponse<bool>.ErrorResponse("Event not found", 404);

            var updateRequest = new UpdateEventRequest
            {
                RegistrationOpen = !eventResponse.Data!.RegistrationOpen
            };

            var updateResponse = await UpdateEventAsync(eventId, updateRequest);

            return ApiResponse<bool>.SuccessResponse(
                updateResponse.Success,
                $"Registration {(updateRequest.RegistrationOpen == true ? "opened" : "closed")} successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error toggling registration: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Toggle meeting link visibility
    /// </summary>
    public async Task<ApiResponse<bool>> ToggleMeetingVisibilityAsync(string eventId)
    {
        try
        {
            var eventResponse = await GetEventByIdAsync(eventId);

            if (!eventResponse.Success)
                return ApiResponse<bool>.ErrorResponse("Event not found", 404);

            var updateRequest = new UpdateEventRequest
            {
                ShowMeeting = !eventResponse.Data!.ShowMeeting
            };

            var updateResponse = await UpdateEventAsync(eventId, updateRequest);

            return ApiResponse<bool>.SuccessResponse(
                updateResponse.Success,
                "Meeting link visibility toggled successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error toggling meeting visibility: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Change event status
    /// </summary>
    public async Task<ApiResponse<EventDto>> ChangeEventStatusAsync(
        string eventId,
        EventStatus newStatus)
    {
        try
        {
            var updateRequest = new UpdateEventRequest { Status = newStatus };
            return await UpdateEventAsync(eventId, updateRequest);
        }
        catch (Exception ex)
        {
            return ApiResponse<EventDto>.ErrorResponse(
                $"Error changing event status: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Get upcoming events (for homepage)
    /// </summary>
    public async Task<ApiResponse<List<EventDto>>> GetUpcomingEventsAsync(int count = 6)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var events = dataRows
                .Select(EventMapper.FromSheetRow)
                .Where(e => e.Status == EventStatus.Published)
                .Where(e => e.EventDate >= DateTime.UtcNow.Date)
                .OrderBy(e => e.EventDate)
                .Take(count)
                .ToList();

            var eventDtos = events.Select(MapToDto).ToList();

            return ApiResponse<List<EventDto>>.SuccessResponse(
                eventDtos, "Upcoming events retrieved successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<List<EventDto>>.ErrorResponse(
                $"Error retrieving upcoming events: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Get event statistics
    /// </summary>
    public async Task<ApiResponse<EventStatisticsDto>> GetEventStatisticsAsync(string eventId)
    {
        try
        {
            var stats = new EventStatisticsDto
            {
                EventId = eventId,
                TotalRegistrations = 0,
                ConfirmedRegistrations = 0,
                PaidRegistrations = 0,
                AttendedCount = 0,
                CancelledCount = 0,
                TotalRevenue = 0,
                AvailableSpots = 0,
                AttendanceRate = 0,
                DaysUntilEvent = 0
            };

            return ApiResponse<EventStatisticsDto>.SuccessResponse(
                stats, "Event statistics retrieved successfully (placeholder)"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<EventStatisticsDto>.ErrorResponse(
                $"Error retrieving statistics: {ex.Message}", 500
            );
        }
    }

    /// <summary>
    /// Send certificate emails to all attendees — delegated to EmailService
    /// </summary>
    public async Task<ApiResponse<NotificationResultDto>> SendAllCertificateEmailsAsync(string eventId)
    {
        return await _emailService.SendAllCertificateEmailsAsync(eventId);
    }

    /// <summary>
    /// Map Event entity to EventDto
    /// </summary>
    private EventDto MapToDto(Event entity)
    {
        var tags = JsonSerializer.Deserialize<List<string>>(entity.TagsJson) ?? new List<string>();
        var speakerIds = JsonSerializer.Deserialize<List<string>>(entity.SpeakerIdsJson) ?? new List<string>();

        return new EventDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Description = entity.Description,
            Type = entity.Type,
            EventDate = entity.EventDate,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            Location = entity.Location,
            MeetingLink = entity.MeetingLink,
            BannerImageUrl = entity.BannerImageUrl,
            Price = entity.Price,
            Capacity = entity.Capacity,
            RegistrationDeadline = entity.RegistrationDeadline,
            ShowAgenda = entity.ShowAgenda,
            ShowMeeting = entity.ShowMeeting,
            RegistrationOpen = entity.RegistrationOpen,
            Status = entity.Status,
            Tags = tags,
            SpeakerIds = speakerIds,
            RegisteredCount = 0,
            IsMultiDay = entity.IsMultiDay,
            EndDate = entity.EndDate,
            DurationDays = entity.DurationDays,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}