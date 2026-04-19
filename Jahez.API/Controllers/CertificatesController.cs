using Jahez.Application.DTOs.Certificate;
using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Notification;
using Jahez.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jahez.API.Controllers;

/// <summary>
/// Certificates API Controller
/// Handles certificate generation, verification, and downloads
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CertificatesController : ControllerBase
{
    private readonly ICertificateService _certificateService;
    private readonly ILogger<CertificatesController> _logger;
    private readonly IRegistrationService _registrationService;
    private readonly IEmailService _emailService;

    // ✅ أضف ILogger في الكونستركتور
    public CertificatesController(
        ICertificateService certificateService,
        ILogger<CertificatesController> logger,
        IRegistrationService registrationService,
        IEmailService emailService)
    {
        _certificateService = certificateService;
        _logger = logger;             // ✅ الإضافة المهمة
        _registrationService = registrationService;
        _emailService = emailService;
    }

    /// <summary>
    /// Verify certificate by code (PUBLIC)
    /// </summary>
    [HttpGet("verify")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<CertificateDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> VerifyCertificate([FromQuery] string code)
    {
        _logger.LogInformation("Verifying certificate with code: {Code}", code);

        if (string.IsNullOrEmpty(code))
        {
            return BadRequest(ApiResponse<CertificateDto>.ErrorResponse(
                "Verification code is required", 400));
        }

        var response = await _certificateService.VerifyCertificateAsync(code);

        if (!response.Success)
            return StatusCode(response.StatusCode, response);

        return Ok(response);
    }

    /// <summary>
    /// Get certificate by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<CertificateDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetCertificateById(string id)
    {
        _logger.LogInformation("Getting certificate by ID: {CertificateId}", id);

        var response = await _certificateService.GetCertificateByIdAsync(id);

        if (!response.Success)
            return StatusCode(response.StatusCode, response);

        return Ok(response);
    }

    /// <summary>
    /// Get certificate by registration ID
    /// </summary>
    [HttpGet("registration/{registrationId}")]
    [ProducesResponseType(typeof(ApiResponse<CertificateDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetCertificateByRegistrationId(string registrationId)
    {
        _logger.LogInformation(
            "Getting certificate by registration ID: {RegistrationId}", registrationId);

        var response = await _certificateService
            .GetCertificateByRegistrationIdAsync(registrationId);

        if (!response.Success)
            return StatusCode(response.StatusCode, response);

        return Ok(response);
    }

    /// <summary>
    /// Download certificate as PDF
    /// </summary>
    [HttpGet("{id}/download")]
    [ProducesResponseType(typeof(FileContentResult), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DownloadCertificate(string id)
    {
        _logger.LogInformation("Downloading certificate: {CertificateId}", id);

        var response = await _certificateService.DownloadCertificateAsync(id);

        if (!response.Success)
            return StatusCode(response.StatusCode, response);

        return File(
            response.Data!,
            "application/pdf",
            $"certificate_{id}_{DateTime.UtcNow:yyyyMMdd}.pdf"
        );
    }

    /// <summary>
    /// Generate certificate for registration (ADMIN)
    /// </summary>
    [HttpPost("generate/{registrationId}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<CertificateDto>), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GenerateCertificate(string registrationId)
    {
        _logger.LogInformation(
            "Generating certificate for registration: {RegistrationId}", registrationId);

        var response = await _certificateService.GenerateCertificateAsync(registrationId);

        if (!response.Success)
            return StatusCode(response.StatusCode, response);

        return CreatedAtAction(
            nameof(GetCertificateById),
            new { id = response.Data!.Id },
            response
        );
    }

    /// <summary>
    /// Regenerate certificate (ADMIN)
    /// </summary>
    [HttpPost("{id}/regenerate")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<CertificateDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> RegenerateCertificate(string id)
    {
        _logger.LogInformation("Regenerating certificate: {CertificateId}", id);

        var response = await _certificateService.RegenerateCertificateAsync(id);

        if (!response.Success)
            return StatusCode(response.StatusCode, response);

        return Ok(response);
    }

    /// <summary>
    /// Revoke certificate (ADMIN)
    /// </summary>
    [HttpPost("{id}/revoke")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> RevokeCertificate(
        string id,
        [FromBody] RevokeCertificateRequest request)
    {
        _logger.LogInformation("Revoking certificate: {CertificateId}", id);

        var response = await _certificateService.RevokeCertificateAsync(id, request.Reason);

        if (!response.Success)
            return StatusCode(response.StatusCode, response);

        return Ok(response);
    }

    /// <summary>
    /// Get all certificates for event (ADMIN)
    /// </summary>
    [HttpGet("event/{eventId}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<List<CertificateDto>>), 200)]
    public async Task<IActionResult> GetEventCertificates(string eventId)
    {
        _logger.LogInformation("Getting certificates for event: {EventId}", eventId);

        var response = await _certificateService.GetEventCertificatesAsync(eventId);

        if (!response.Success)
            return StatusCode(response.StatusCode, response);

        return Ok(response);
    }

    /// <summary>
    /// Batch generate certificates for all attendees (ADMIN)
    /// </summary>
    [HttpPost("event/{eventId}/batch-generate")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<int>), 200)]
    public async Task<IActionResult> BatchGenerateCertificates(string eventId)
    {
        _logger.LogInformation(
            "Batch generating certificates for event: {EventId}", eventId);

        var response = await _certificateService.BatchGenerateCertificatesAsync(eventId);

        if (!response.Success)
            return StatusCode(response.StatusCode, response);

        return Ok(response);
    }

    [HttpPost("{id}/send-email")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> SendCertificateEmail(string id)
    {
        _logger.LogInformation("Sending certificate email for: {CertificateId}", id);

        // 1) Get certificate
        var certResponse = await _certificateService.GetCertificateByIdAsync(id);
        if (!certResponse.Success || certResponse.Data == null)
        {
            _logger.LogWarning("Certificate not found: {CertificateId}", id);
            return NotFound(ApiResponse<bool>.ErrorResponse("Certificate not found", 404));
        }

        var cert = certResponse.Data;

        // 2) Certificate لازم يكون مربوط بـ registration
        if (string.IsNullOrWhiteSpace(cert.RegistrationId))
        {
            return BadRequest(ApiResponse<bool>.ErrorResponse(
                "Certificate has no associated registration", 400));
        }

        // 3) Get registration for THIS certificate only
        var regResponse = await _registrationService.GetRegistrationByIdAsync(cert.RegistrationId);
        if (!regResponse.Success || regResponse.Data == null)
        {
            _logger.LogWarning(
                "Registration not found for certificate {CertificateId}, registrationId: {RegistrationId}",
                id, cert.RegistrationId);

            return NotFound(ApiResponse<bool>.ErrorResponse(
                "Registration not found for this certificate", 404));
        }

        var email = regResponse.Data.Email;

        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(ApiResponse<bool>.ErrorResponse(
                $"No email found for attendee: {cert.AttendeeName}", 400));
        }

        _logger.LogInformation(
            "Certificate {CertificateId} will be sent ONLY to {Email} (RegistrationId: {RegistrationId})",
            id, email, cert.RegistrationId);

        // 4) Send email
        var result = await _emailService.SendCertificateReadyAsync(id, email);

        // 5) Update email status in sheet
        await _certificateService.UpdateEmailStatusAsync(
            id,
            result.Success ? "Sent" : "Failed"
        );

        return result.Success
            ? Ok(ApiResponse<bool>.SuccessResponse(
                true,
                $"Certificate email sent successfully to {email}"
            ))
            : StatusCode(result.StatusCode, result);
    }
    /// <summary>
    /// Send certificate emails to ALL attendees of an event (ADMIN)
    /// </summary>
    [HttpPost("event/{eventId}/send-all-emails")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<NotificationResultDto>), 200)]
    public async Task<IActionResult> SendAllCertificateEmails(string eventId)
    {
        _logger.LogInformation(
            "Sending all certificate emails for event: {EventId}", eventId);

        var result = await _emailService.SendAllCertificateEmailsAsync(eventId);

        _logger.LogInformation(
            "Email send complete — Success: {S}, Failed: {F}, Total: {T}",
            result.Data?.SuccessCount ?? 0,
            result.Data?.FailureCount ?? 0,
            result.Data?.TotalRecipients ?? 0);

        return result.Success
            ? Ok(result)
            : StatusCode(result.StatusCode, result);
    }
}

/// <summary>
/// Request to revoke certificate
/// </summary>
public class RevokeCertificateRequest
{
    public string Reason { get; set; } = string.Empty;
}