using Jahez.Application.DTOs.Common;
using Jahez.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jahez.API.Controllers;

/// <summary>
/// Attendance API Controller
/// Handles QR check-in and attendance tracking
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;
    private readonly ILogger<AttendanceController> _logger;

    public AttendanceController(
        IAttendanceService attendanceService,
        ILogger<AttendanceController> logger)
    {
        _attendanceService = attendanceService;
        _logger = logger;
    }

    /// <summary>
    /// Check-in attendee (QR or manual)
    /// </summary>
    [HttpPost("checkin")]
    [ProducesResponseType(typeof(ApiResponse<AttendanceDto>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CheckIn([FromBody] CheckInRequest request)
    {
        _logger.LogInformation(
            "Check-in request for registration: {RegistrationId}",
            request.RegistrationId
        );

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<AttendanceDto>.ErrorResponse(
                "Invalid request data",
                400,
                ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
            ));
        }

        var response = await _attendanceService.CheckInAsync(request);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get attendance for event (ADMIN)
    /// </summary>
    [HttpGet("event/{eventId}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<List<AttendanceDto>>), 200)]
    public async Task<IActionResult> GetEventAttendance(string eventId)
    {
        _logger.LogInformation("Getting attendance for event: {EventId}", eventId);

        var response = await _attendanceService.GetEventAttendanceAsync(eventId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get attendance by registration ID
    /// </summary>
    [HttpGet("registration/{registrationId}")]
    [ProducesResponseType(typeof(ApiResponse<AttendanceDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetAttendanceByRegistrationId(string registrationId)
    {
        _logger.LogInformation(
            "Getting attendance for registration: {RegistrationId}",
            registrationId
        );

        var response = await _attendanceService.GetAttendanceByRegistrationIdAsync(registrationId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Mark attendance manually (ADMIN)
    /// </summary>
    [HttpPost("mark-manual")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<AttendanceDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> MarkAttendanceManually(
        [FromBody] MarkAttendanceRequest request)
    {
        _logger.LogInformation(
            "Manually marking attendance for registration: {RegistrationId}",
            request.RegistrationId
        );

        var adminUsername = User.Identity?.Name ?? "Unknown";

        var response = await _attendanceService.MarkAttendanceManuallyAsync(
            request.RegistrationId,
            adminUsername
        );

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Cancel check-in (ADMIN)
    /// </summary>
    [HttpDelete("{attendanceId}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CancelCheckIn(string attendanceId)
    {
        _logger.LogInformation("Cancelling check-in: {AttendanceId}", attendanceId);

        var response = await _attendanceService.CancelCheckInAsync(attendanceId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Get attendance statistics for event (ADMIN)
    /// </summary>
    [HttpGet("event/{eventId}/statistics")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<AttendanceStatisticsDto>), 200)]
    public async Task<IActionResult> GetAttendanceStatistics(string eventId)
    {
        _logger.LogInformation("Getting attendance statistics for event: {EventId}", eventId);

        var response = await _attendanceService.GetAttendanceStatisticsAsync(eventId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Export attendance list as CSV (ADMIN)
    /// </summary>
    [HttpGet("event/{eventId}/export")]
    [Authorize]
    [ProducesResponseType(typeof(FileContentResult), 200)]
    public async Task<IActionResult> ExportAttendanceList(string eventId)
    {
        _logger.LogInformation("Exporting attendance list for event: {EventId}", eventId);

        var response = await _attendanceService.ExportAttendanceListAsync(eventId);

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return File(
            response.Data!,
            "text/csv",
            $"attendance_{eventId}_{DateTime.UtcNow:yyyyMMdd}.csv"
        );
    }
}

/// <summary>
/// Request to mark attendance manually
/// </summary>
public class MarkAttendanceRequest
{
    public string RegistrationId { get; set; } = string.Empty;
}