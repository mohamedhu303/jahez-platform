using Jahez.Application.DTOs.Auth;
using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Dashboard;
using Jahez.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jahez.API.Controllers;

/// <summary>
/// Admin authentication controller
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AdminController> _logger;

    /// <summary>
    /// Admin login (PUBLIC)
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        _logger.LogInformation("Admin login attempt for username: {Username}", request.Username);

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<LoginResponse>.ErrorResponse(
                "Invalid request data",
                400,
                ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
            ));
        }

        var response = await _authService.LoginAsync(request);

        if (!response.Success)
        {
            _logger.LogWarning("Failed login attempt for username: {Username}", request.Username);
            return StatusCode(response.StatusCode, response);
        }

        _logger.LogInformation("Successful login for username: {Username}", request.Username);
        return Ok(response);
    }

    /// <summary>
    /// Create default admin user (SEED - run once)
    /// </summary>
    [HttpPost("seed")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> SeedDefaultAdmin()
    {
        _logger.LogInformation("Creating default admin user");

        var response = await _authService.CreateDefaultAdminAsync();

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Test protected endpoint (requires JWT)
    /// </summary>
    [HttpGet("protected")]
    [Authorize]
    [ProducesResponseType(200)]
    [ProducesResponseType(401)]
    public IActionResult TestProtectedEndpoint()
    {
        var username = User.Identity?.Name ?? "Unknown";
        var email = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Email)?.Value;

        return Ok(new
        {
            Message = "This is a protected endpoint",
            Username = username,
            Email = email,
            Timestamp = DateTime.UtcNow
        });
    }

    private readonly IDashboardService _dashboardService;

    public AdminController(
        IAuthService authService,
        IDashboardService dashboardService,
        ILogger<AdminController> logger)
    {
        _authService = authService;
        _dashboardService = dashboardService;
        _logger = logger;
    }

    /// <summary>
    /// Get dashboard statistics (ADMIN - requires JWT)
    /// </summary>
    [HttpGet("dashboard/stats")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<DashboardStatsDto>), 200)]
    public async Task<IActionResult> GetDashboardStats()
    {
        _logger.LogInformation("Getting dashboard statistics");

        var response = await _dashboardService.GetDashboardStatsAsync();

        if (!response.Success)
        {
            return StatusCode(response.StatusCode, response);
        }

        return Ok(response);
    }
}