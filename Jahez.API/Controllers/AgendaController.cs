using Jahez.Application.DTOs.Agenda;
using Jahez.Application.DTOs.Common;
using Jahez.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Jahez.API.Controllers;

/// <summary>
/// Agenda API Controller
/// Handles event agenda/schedule operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AgendaController : ControllerBase
{
    private readonly IAgendaService _agendaService;
    private readonly ILogger<AgendaController> _logger;

    public AgendaController(
        IAgendaService agendaService,
        ILogger<AgendaController> logger)
    {
        _agendaService = agendaService;
        _logger = logger;
    }

    /// <summary>
    /// Get event agenda (grouped by day)
    /// </summary>
    [HttpGet("event/{eventId}")]
    [ProducesResponseType(typeof(ApiResponse<Dictionary<int, List<AgendaItemDto>>>), 200)]
    public async Task<IActionResult> GetEventAgenda(string eventId)
    {
        _logger.LogInformation("Getting agenda for event {EventId}", eventId);

        var response = await _agendaService.GetEventAgendaAsync(eventId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get agenda for specific day
    /// </summary>
    [HttpGet("event/{eventId}/day/{dayNumber}")]
    [ProducesResponseType(typeof(ApiResponse<List<AgendaItemDto>>), 200)]
    public async Task<IActionResult> GetAgendaByDay(string eventId, int dayNumber)
    {
        _logger.LogInformation(
            "Getting agenda for event {EventId}, day {DayNumber}",
            eventId,
            dayNumber
        );

        var response = await _agendaService.GetAgendaByDayAsync(eventId, dayNumber);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get agenda item by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<AgendaItemDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetAgendaItemById(string id)
    {
        _logger.LogInformation("Getting agenda item by ID: {AgendaItemId}", id);

        var response = await _agendaService.GetAgendaItemByIdAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Create agenda item (ADMIN)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<AgendaItemDto>), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> CreateAgendaItem(
        [FromBody] CreateAgendaItemRequest request)
    {
        _logger.LogInformation(
            "Creating agenda item for event {EventId}: {Title}",
            request.EventId,
            request.Title
        );

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<AgendaItemDto>.ErrorResponse(
                "Invalid request data",
                400,
                ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
            ));
        }

        var response = await _agendaService.CreateAgendaItemAsync(request);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return CreatedAtAction(
            nameof(GetAgendaItemById),
            new { id = response.Data!.Id },
            response
        );
    }

    /// <summary>
    /// Update agenda item (ADMIN)
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<AgendaItemDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateAgendaItem(
        string id,
        [FromBody] CreateAgendaItemRequest request)
    {
        _logger.LogInformation("Updating agenda item: {AgendaItemId}", id);

        var response = await _agendaService.UpdateAgendaItemAsync(id, request);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Delete agenda item (ADMIN)
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteAgendaItem(string id)
    {
        _logger.LogInformation("Deleting agenda item: {AgendaItemId}", id);

        var response = await _agendaService.DeleteAgendaItemAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Reorder agenda items (ADMIN)
    /// </summary>
    [HttpPatch("event/{eventId}/reorder")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> ReorderAgendaItems(
        string eventId,
        [FromBody] ReorderRequest request)
    {
        _logger.LogInformation("Reordering agenda items for event {EventId}", eventId);

        var response = await _agendaService.ReorderAgendaItemsAsync(eventId, request.NewOrder);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Duplicate agenda item (ADMIN)
    /// </summary>
    [HttpPost("{id}/duplicate")]
    [ProducesResponseType(typeof(ApiResponse<AgendaItemDto>), 201)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DuplicateAgendaItem(string id)
    {
        _logger.LogInformation("Duplicating agenda item: {AgendaItemId}", id);

        var response = await _agendaService.DuplicateAgendaItemAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return CreatedAtAction(
            nameof(GetAgendaItemById),
            new { id = response.Data!.Id },
            response
        );
    }

    [HttpGet("event/{eventId}/admin")]
    public async Task<IActionResult> GetAllAgendaForAdmin(string eventId)
    {
        var response = await _agendaService.GetAllAgendaItemsForAdminAsync(eventId);
        return response.Success ? Ok(response) : StatusCode(response.StatusCode, response);
    }
}

/// <summary>
/// Request to reorder agenda items
/// </summary>
public class ReorderRequest
{
    /// <summary>
    /// Dictionary of AgendaItemId -> new DisplayOrder
    /// </summary>
    public Dictionary<string, int> NewOrder { get; set; } = new();
}