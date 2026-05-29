using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Registration;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Jahez.API.Controllers;

/// <summary>
/// Registrations API Controller
/// Handles event registration operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class RegistrationsController : ControllerBase
{
    private readonly IRegistrationService _registrationService;
    private readonly ILogger<RegistrationsController> _logger;

    public RegistrationsController(
        IRegistrationService registrationService,
        ILogger<RegistrationsController> logger)
    {
        _registrationService = registrationService;
        _logger = logger;
    }

    /// <summary>
    /// Create new registration (PUBLIC - no auth required)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<RegistrationDto>), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CreateRegistration(
        [FromBody] CreateRegistrationRequest request)
    {
        _logger.LogInformation(
            "Creating registration for event {EventId} - Email: {Email}",
            request.EventId,
            request.Email
        );

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<RegistrationDto>.ErrorResponse(
                "Invalid request data",
                400,
                ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
            ));
        }

        var response = await _registrationService.CreateRegistrationAsync(request);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return CreatedAtAction(
            nameof(GetRegistrationById),
            new { id = response.Data!.Id },
            response
        );
    }

    /// <summary>
    /// Get registration by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<RegistrationDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetRegistrationById(string id)
    {
        _logger.LogInformation("Getting registration by ID: {RegistrationId}", id);

        var response = await _registrationService.GetRegistrationByIdAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get all registrations for an event (ADMIN)
    /// </summary>
    [HttpGet("event/{eventId}")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResult<RegistrationDto>>), 200)]
    public async Task<IActionResult> GetEventRegistrations(
        string eventId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10000,
        [FromQuery] RegistrationStatus? status = null,
        [FromQuery] string? searchTerm = null)
    {
        _logger.LogInformation(
            "Getting registrations for event {EventId} - Page: {PageNumber}",
            eventId,
            pageNumber
        );

        var response = await _registrationService.GetEventRegistrationsAsync(
            eventId,
            pageNumber,
            pageSize,
            status,
            searchTerm
        );

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get all registrations (ADMIN)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResult<RegistrationDto>>), 200)]
    public async Task<IActionResult> GetAllRegistrations(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10000)
    {
        _logger.LogInformation("Getting all registrations - Page: {PageNumber}", pageNumber);

        var response = await _registrationService.GetAllRegistrationsAsync(
            pageNumber,
            pageSize
        );

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Update registration status (ADMIN)
    /// </summary>
    [HttpPatch("{id}/status")]
    [ProducesResponseType(typeof(ApiResponse<RegistrationDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateStatus(
        string id,
        [FromBody] UpdateStatusRequest request)
    {
        _logger.LogInformation(
            "Updating status for registration {RegistrationId} to {Status}",
            id,
            request.Status
        );

        var response = await _registrationService.UpdateRegistrationStatusAsync(
            id,
            request.Status
        );

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Mark registration as paid (ADMIN)
    /// </summary>
    [HttpPatch("{id}/mark-paid")]
    [ProducesResponseType(typeof(ApiResponse<RegistrationDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> MarkAsPaid(
        string id,
        [FromBody] MarkAsPaidRequest request)
    {
        _logger.LogInformation(
            "Marking registration {RegistrationId} as paid - Transaction: {TransactionId}",
            id,
            request.TransactionId
        );

        var response = await _registrationService.MarkAsPaidAsync(
            id,
            request.TransactionId
        );

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Cancel registration
    /// </summary>
    [HttpPatch("{id}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CancelRegistration(string id)
    {
        _logger.LogInformation("Cancelling registration {RegistrationId}", id);

        var response = await _registrationService.CancelRegistrationAsync(id);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Check if email is already registered for event
    /// </summary>
    [HttpGet("check-email")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> CheckEmail(
        [FromQuery] string eventId,
        [FromQuery] string email)
    {
        _logger.LogInformation(
            "Checking if email {Email} is registered for event {EventId}",
            email,
            eventId
        );

        var response = await _registrationService.IsEmailRegisteredAsync(eventId, email);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Validate promo code
    /// </summary>
    [HttpPost("validate-promo")]
    [ProducesResponseType(typeof(ApiResponse<PromoCodeValidationDto>), 200)]
    public async Task<IActionResult> ValidatePromoCode(
        [FromBody] ValidatePromoCodeRequest request)
    {
        _logger.LogInformation(
            "Validating promo code {PromoCode} for event {EventId}",
            request.PromoCode,
            request.EventId
        );

        var response = await _registrationService.ValidatePromoCodeAsync(
            request.EventId,
            request.PromoCode
        );

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Export registrations to CSV (ADMIN)
    /// </summary>
    [HttpGet("event/{eventId}/export")]
    [ProducesResponseType(typeof(FileContentResult), 200)]
    public async Task<IActionResult> ExportToCsv(string eventId)
    {
        _logger.LogInformation("Exporting registrations for event {EventId} to CSV", eventId);

        var response = await _registrationService.ExportRegistrationsToCsvAsync(eventId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return File(
            response.Data!,
            "text/csv",
            $"registrations_{eventId}_{DateTime.UtcNow:yyyyMMdd}.csv"
        );
    }
}

/// <summary>
/// Request to update registration status
/// </summary>
public class UpdateStatusRequest
{
    public RegistrationStatus Status { get; set; }
}

/// <summary>
/// Request to mark registration as paid
/// </summary>
public class MarkAsPaidRequest
{
    public string TransactionId { get; set; } = string.Empty;
}

/// <summary>
/// Request to validate promo code
/// </summary>
public class ValidatePromoCodeRequest
{
    public string EventId { get; set; } = string.Empty;
    public string PromoCode { get; set; } = string.Empty;
}