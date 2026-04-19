using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Event;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Jahez.API.Controllers;

/// <summary>
/// Events API Controller
/// Handles all event-related endpoints
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;
    private readonly ILogger<EventsController> _logger;

    public EventsController(
        IEventService eventService,
        ILogger<EventsController> logger)
    {
        _eventService = eventService;
        _logger = logger;
    }

    /// <summary>
    /// Get all published events (public endpoint)
    /// </summary>
    /// <param name="pageNumber">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 10)</param>
    /// <param name="type">Filter by event type (optional)</param>
    /// <param name="searchTerm">Search term (optional)</param>
    /// <returns>Paginated list of events</returns>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResult<EventDto>>), 200)]
    public async Task<IActionResult> GetPublishedEvents(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] EventType? type = null,
        [FromQuery] string? searchTerm = null)
    {
        _logger.LogInformation("Getting published events - Page: {PageNumber}, Size: {PageSize}",
            pageNumber, pageSize);

        var response = await _eventService.GetPublishedEventsAsync(
            pageNumber,
            pageSize,
            type,
            searchTerm);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get all events (admin endpoint - includes drafts)
    /// </summary>
    [HttpGet("admin")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResult<EventDto>>), 200)]
    public async Task<IActionResult> GetAllEvents(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] EventStatus? status = null)
    {
        _logger.LogInformation("Getting all events - Page: {PageNumber}", pageNumber);

        var response = await _eventService.GetAllEventsAsync(pageNumber, pageSize, status);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get event by ID
    /// </summary>
    /// <param name="id">Event ID</param>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetEventById(string id)
    {
        _logger.LogInformation("Getting event by ID: {EventId}", id);

        var response = await _eventService.GetEventByIdAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Create new event
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> CreateEvent([FromBody] CreateEventRequest request)
    {
        _logger.LogInformation("Creating new event: {EventTitle}", request.Title);

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<EventDto>.ErrorResponse(
                "Invalid request data",
                400,
                ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
            ));
        }

        var response = await _eventService.CreateEventAsync(request);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return CreatedAtAction(
            nameof(GetEventById),
            new { id = response.Data!.Id },
            response
        );
    }

    /// <summary>
    /// Update existing event
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateEvent(
        string id,
        [FromBody] UpdateEventRequest request)
    {
        _logger.LogInformation("Updating event: {EventId}", id);

        var response = await _eventService.UpdateEventAsync(id, request);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Delete event
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteEvent(string id)
    {
        _logger.LogInformation("Deleting event: {EventId}", id);

        var response = await _eventService.DeleteEventAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Toggle registration open/closed
    /// </summary>
    [HttpPatch("{id}/toggle-registration")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> ToggleRegistration(string id)
    {
        _logger.LogInformation("Toggling registration for event: {EventId}", id);

        var response = await _eventService.ToggleRegistrationAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Toggle meeting link visibility
    /// </summary>
    [HttpPatch("{id}/toggle-meeting")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> ToggleMeetingVisibility(string id)
    {
        _logger.LogInformation("Toggling meeting visibility for event: {EventId}", id);

        var response = await _eventService.ToggleMeetingVisibilityAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Change event status
    /// </summary>
    [HttpPatch("{id}/status")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), 200)]
    public async Task<IActionResult> ChangeStatus(
        string id,
        [FromBody] ChangeStatusRequest request)
    {
        _logger.LogInformation("Changing status for event: {EventId} to {NewStatus}",
            id, request.Status);

        var response = await _eventService.ChangeEventStatusAsync(id, request.Status);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get upcoming events (for homepage)
    /// </summary>
    [HttpGet("upcoming")]
    [ProducesResponseType(typeof(ApiResponse<List<EventDto>>), 200)]
    public async Task<IActionResult> GetUpcomingEvents([FromQuery] int count = 6)
    {
        _logger.LogInformation("Getting upcoming events - Count: {Count}", count);

        var response = await _eventService.GetUpcomingEventsAsync(count);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get event statistics
    /// </summary>
    [HttpGet("{id}/statistics")]
    [ProducesResponseType(typeof(ApiResponse<EventStatisticsDto>), 200)]
    public async Task<IActionResult> GetStatistics(string id)
    {
        _logger.LogInformation("Getting statistics for event: {EventId}", id);

        var response = await _eventService.GetEventStatisticsAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }
}

/// <summary>
/// Request to change event status
/// </summary>
public class ChangeStatusRequest
{
    public EventStatus Status { get; set; }
}