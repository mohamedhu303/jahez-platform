using Jahez.Application.DTOs.Common;

namespace Jahez.Application.Interfaces.Services;

/// <summary>
/// Service interface for Attendance/Check-in operations
/// </summary>
public interface IAttendanceService
{
    /// <summary>
    /// Record check-in (QR code scan or manual)
    /// </summary>
    Task<ApiResponse<AttendanceDto>> CheckInAsync(CheckInRequest request);

    /// <summary>
    /// Get attendance for event (admin only)
    /// </summary>
    Task<ApiResponse<List<AttendanceDto>>> GetEventAttendanceAsync(string eventId);

    /// <summary>
    /// Get attendance by registration ID
    /// </summary>
    Task<ApiResponse<AttendanceDto>> GetAttendanceByRegistrationIdAsync(string registrationId);

    /// <summary>
    /// Mark attendance manually (admin only)
    /// </summary>
    Task<ApiResponse<AttendanceDto>> MarkAttendanceManuallyAsync(
        string registrationId,
        string adminUsername);

    /// <summary>
    /// Cancel check-in (admin only)
    /// </summary>
    Task<ApiResponse<bool>> CancelCheckInAsync(string attendanceId);

    /// <summary>
    /// Get attendance statistics for event
    /// </summary>
    Task<ApiResponse<AttendanceStatisticsDto>> GetAttendanceStatisticsAsync(string eventId);

    /// <summary>
    /// Export attendance list (admin only)
    /// </summary>
    Task<ApiResponse<byte[]>> ExportAttendanceListAsync(string eventId);
}

/// <summary>
/// Check-in request DTO
/// </summary>
public class CheckInRequest
{
    public string RegistrationId { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
    public string CheckInMethod { get; set; } = "QR"; // QR or Manual
    public string? CheckedInBy { get; set; } // Admin username if manual
    public string? DeviceInfo { get; set; }
    public string? IpAddress { get; set; }
}

/// <summary>
/// Attendance DTO
/// </summary>
public class AttendanceDto
{
    public string Id { get; set; } = string.Empty;
    public string RegistrationId { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
    public DateTime CheckInTime { get; set; }
    public string? CheckInMethod { get; set; }
    public string? CheckedInBy { get; set; }
    public bool IsValid { get; set; }

    public string? AttendeeName { get; set; }
    public string? AttendeeEmail { get; set; }
    public string? AttendeePhone { get; set; }  
}

/// <summary>
/// Attendance statistics DTO
/// </summary>
public class AttendanceStatisticsDto
{
    public string EventId { get; set; } = string.Empty;
    public int TotalRegistrations { get; set; }
    public int TotalAttendees { get; set; }
    public int PendingCheckIns { get; set; }
    public double AttendanceRate { get; set; }
    public DateTime? FirstCheckInTime { get; set; }
    public DateTime? LastCheckInTime { get; set; }
}