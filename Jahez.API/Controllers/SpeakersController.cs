using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Speaker;
using Jahez.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Jahez.API.Controllers;

/// <summary>
/// Speakers API Controller
/// Handles speaker management operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SpeakersController : ControllerBase
{
    private readonly ISpeakerService _speakerService;
    private readonly ILogger<SpeakersController> _logger;

    public SpeakersController(
        ISpeakerService speakerService,
        ILogger<SpeakersController> logger)
    {
        _speakerService = speakerService;
        _logger = logger;
    }

    /// <summary>
    /// Get all active speakers
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<SpeakerDto>>), 200)]
    public async Task<IActionResult> GetAllSpeakers()
    {
        _logger.LogInformation("Getting all speakers");

        var response = await _speakerService.GetAllSpeakersAsync();

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get featured speakers (for homepage)
    /// </summary>
    [HttpGet("featured")]
    [ProducesResponseType(typeof(ApiResponse<List<SpeakerDto>>), 200)]
    public async Task<IActionResult> GetFeaturedSpeakers()
    {
        _logger.LogInformation("Getting featured speakers");

        var response = await _speakerService.GetFeaturedSpeakersAsync();

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get speaker by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<SpeakerDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetSpeakerById(string id)
    {
        _logger.LogInformation("Getting speaker by ID: {SpeakerId}", id);

        var response = await _speakerService.GetSpeakerByIdAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get speakers for specific event
    /// </summary>
    [HttpGet("event/{eventId}")]
    [ProducesResponseType(typeof(ApiResponse<List<SpeakerDto>>), 200)]
    public async Task<IActionResult> GetEventSpeakers(string eventId)
    {
        _logger.LogInformation("Getting speakers for event {EventId}", eventId);

        var response = await _speakerService.GetEventSpeakersAsync(eventId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Create new speaker (ADMIN)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<SpeakerDto>), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> CreateSpeaker([FromBody] CreateSpeakerRequest request)
    {
        _logger.LogInformation("Creating new speaker: {SpeakerName}", request.Name);

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<SpeakerDto>.ErrorResponse(
                "Invalid request data",
                400,
                ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
            ));
        }

        var response = await _speakerService.CreateSpeakerAsync(request);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return CreatedAtAction(
            nameof(GetSpeakerById),
            new { id = response.Data!.Id },
            response
        );
    }

    /// <summary>
    /// Update speaker (ADMIN)
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<SpeakerDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateSpeaker(
        string id,
        [FromBody] CreateSpeakerRequest request)
    {
        _logger.LogInformation("Updating speaker: {SpeakerId}", id);

        var response = await _speakerService.UpdateSpeakerAsync(id, request);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Delete speaker (ADMIN)
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteSpeaker(string id)
    {
        _logger.LogInformation("Deleting speaker: {SpeakerId}", id);

        var response = await _speakerService.DeleteSpeakerAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Toggle featured status (ADMIN)
    /// </summary>
    [HttpPatch("{id}/toggle-featured")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> ToggleFeatured(string id)
    {
        _logger.LogInformation("Toggling featured for speaker: {SpeakerId}", id);

        var response = await _speakerService.ToggleFeaturedAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Assign speaker to event (ADMIN)
    /// </summary>
    [HttpPost("{speakerId}/events/{eventId}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> AssignToEvent(string speakerId, string eventId)
    {
        _logger.LogInformation(
            "Assigning speaker {SpeakerId} to event {EventId}",
            speakerId,
            eventId
        );

        var response = await _speakerService.AssignToEventAsync(speakerId, eventId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Remove speaker from event (ADMIN)
    /// </summary>
    [HttpDelete("{speakerId}/events/{eventId}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> RemoveFromEvent(string speakerId, string eventId)
    {
        _logger.LogInformation(
            "Removing speaker {SpeakerId} from event {EventId}",
            speakerId,
            eventId
        );

        var response = await _speakerService.RemoveFromEventAsync(speakerId, eventId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }
}