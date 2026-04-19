using Jahez.Application.DTOs.Common;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Entities;
using Jahez.Infrastructure.Configuration;
using Jahez.Infrastructure.Mappers;
using Microsoft.Extensions.Options;

namespace Jahez.Infrastructure.Services;

public class AttendanceService : IAttendanceService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly IRegistrationService _registrationService;
    private readonly GoogleSheetsConfig _config;
    private readonly string _sheetName = "Attendance";

    public AttendanceService(
        IGoogleSheetsService sheetsService,
        IRegistrationService registrationService,
        IOptions<GoogleSheetsConfig> config)
    {
        _sheetsService = sheetsService;
        _registrationService = registrationService;
        _config = config.Value;
    }

    /// <summary>
    /// Record check-in (QR or manual)
    /// </summary>
    public async Task<ApiResponse<AttendanceDto>> CheckInAsync(CheckInRequest request)
    {
        try
        {
            // Validate registration exists
            var registrationResponse = await _registrationService
                .GetRegistrationByIdAsync(request.RegistrationId);

            if (!registrationResponse.Success)
            {
                return ApiResponse<AttendanceDto>.ErrorResponse(
                    "Registration not found", 404);
            }

            var registration = registrationResponse.Data!;

            // Check if already checked in
            var existingAttendance = await GetAttendanceByRegistrationIdAsync(
                request.RegistrationId);

            if (existingAttendance.Success && existingAttendance.Data != null)
            {
                return ApiResponse<AttendanceDto>.ErrorResponse(
                    "Already checked in", 409);
            }

            // Create attendance record
            var attendance = new Attendance
            {
                Id = Guid.NewGuid().ToString(),
                RegistrationId = request.RegistrationId,
                EventId = request.EventId,
                CheckInTime = DateTime.UtcNow,
                CheckInMethod = request.CheckInMethod,
                CheckedInBy = request.CheckedInBy,
                DeviceInfo = request.DeviceInfo,
                IpAddress = request.IpAddress,
                IsValid = true,
                CreatedAt = DateTime.UtcNow
            };

            var row = AttendanceMapper.ToSheetRow(attendance);
            var success = await _sheetsService.AppendRowAsync(_sheetName, row);

            if (!success)
            {
                return ApiResponse<AttendanceDto>.ErrorResponse(
                    "Failed to record check-in", 500);
            }

            // ✅ Update registration HasAttended = true
            await UpdateRegistrationAttendanceAsync(request.RegistrationId);

            var dto = new AttendanceDto
            {
                Id = attendance.Id,
                RegistrationId = attendance.RegistrationId,
                EventId = attendance.EventId,
                CheckInTime = attendance.CheckInTime,
                CheckInMethod = attendance.CheckInMethod,
                CheckedInBy = attendance.CheckedInBy,
                IsValid = attendance.IsValid,
                AttendeeName = registration.FullName,
                AttendeeEmail = registration.Email
            };

            return ApiResponse<AttendanceDto>.SuccessResponse(dto, "Check-in successful");
        }
        catch (Exception ex)
        {
            return ApiResponse<AttendanceDto>.ErrorResponse(
                $"Error during check-in: {ex.Message}", 500);
        }
    }

    /// <summary>
    /// Get attendance for event
    /// </summary>
    public async Task<ApiResponse<List<AttendanceDto>>> GetEventAttendanceAsync(string eventId)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var attendances = dataRows
                .Select(AttendanceMapper.FromSheetRow)
                .Where(a => a.EventId == eventId && a.IsValid)
                .OrderByDescending(a => a.CheckInTime)
                .ToList();

            var dtos = new List<AttendanceDto>();

            foreach (var a in attendances)
            {
                var dto = new AttendanceDto
                {
                    Id = a.Id,
                    RegistrationId = a.RegistrationId,
                    EventId = a.EventId,
                    CheckInTime = a.CheckInTime,
                    CheckInMethod = a.CheckInMethod,
                    CheckedInBy = a.CheckedInBy,
                    IsValid = a.IsValid,
                };

                var regResponse = await _registrationService
                    .GetRegistrationByIdAsync(a.RegistrationId);

                if (regResponse.Success && regResponse.Data != null)
                {
                    dto.AttendeeName = regResponse.Data.FullName;
                    dto.AttendeeEmail = regResponse.Data.Email;
                    dto.AttendeePhone = regResponse.Data.PhoneNumber;
                }

                dtos.Add(dto);
            }

            return ApiResponse<List<AttendanceDto>>.SuccessResponse(
                dtos, "Event attendance retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<List<AttendanceDto>>.ErrorResponse(
                $"Error retrieving attendance: {ex.Message}", 500);
        }
    }

    /// <summary>
    /// Get attendance by registration ID
    /// </summary>
    public async Task<ApiResponse<AttendanceDto>> GetAttendanceByRegistrationIdAsync(
        string registrationId)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var attendance = dataRows
                .Select(AttendanceMapper.FromSheetRow)
                .FirstOrDefault(a => a.RegistrationId == registrationId && a.IsValid);

            if (attendance == null)
            {
                return ApiResponse<AttendanceDto>.ErrorResponse(
                    "Attendance record not found", 404);
            }

            var dto = new AttendanceDto
            {
                Id = attendance.Id,
                RegistrationId = attendance.RegistrationId,
                EventId = attendance.EventId,
                CheckInTime = attendance.CheckInTime,
                CheckInMethod = attendance.CheckInMethod,
                CheckedInBy = attendance.CheckedInBy,
                IsValid = attendance.IsValid
            };

            return ApiResponse<AttendanceDto>.SuccessResponse(dto);
        }
        catch (Exception ex)
        {
            return ApiResponse<AttendanceDto>.ErrorResponse(
                $"Error retrieving attendance: {ex.Message}", 500);
        }
    }

    /// <summary>
    /// Mark attendance manually (admin)
    /// </summary>
    public async Task<ApiResponse<AttendanceDto>> MarkAttendanceManuallyAsync(
        string registrationId,
        string adminUsername)
    {
        var request = new CheckInRequest
        {
            RegistrationId = registrationId,
            EventId = "",
            CheckInMethod = "Manual",
            CheckedInBy = adminUsername
        };

        var regResponse = await _registrationService.GetRegistrationByIdAsync(registrationId);
        if (regResponse.Success)
        {
            request.EventId = regResponse.Data!.EventId;
        }

        return await CheckInAsync(request);
    }

    /// <summary>
    /// Cancel check-in (admin)
    /// </summary>
    public async Task<ApiResponse<bool>> CancelCheckInAsync(string attendanceId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, attendanceId);

            if (rowIndex == -1)
            {
                return ApiResponse<bool>.ErrorResponse(
                    "Attendance record not found", 404);
            }

            var success = await _sheetsService.DeleteRowAsync(_sheetName, rowIndex);

            return ApiResponse<bool>.SuccessResponse(
                success, "Check-in cancelled successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error cancelling check-in: {ex.Message}", 500);
        }
    }

    /// <summary>
    /// Get attendance statistics for event
    /// </summary>
    public async Task<ApiResponse<AttendanceStatisticsDto>> GetAttendanceStatisticsAsync(
        string eventId)
    {
        try
        {
            var attendanceResponse = await GetEventAttendanceAsync(eventId);
            var registrationsResponse = await _registrationService
                .GetEventRegistrationsAsync(eventId, 1, int.MaxValue);

            var stats = new AttendanceStatisticsDto
            {
                EventId = eventId,
                TotalAttendees = attendanceResponse.Data?.Count ?? 0,
                TotalRegistrations = registrationsResponse.Data?.TotalCount ?? 0
            };

            if (stats.TotalRegistrations > 0)
            {
                stats.AttendanceRate =
                    (double)stats.TotalAttendees / stats.TotalRegistrations * 100;
            }

            stats.PendingCheckIns = stats.TotalRegistrations - stats.TotalAttendees;

            if (attendanceResponse.Data?.Any() == true)
            {
                stats.FirstCheckInTime = attendanceResponse.Data.Min(a => a.CheckInTime);
                stats.LastCheckInTime = attendanceResponse.Data.Max(a => a.CheckInTime);
            }

            return ApiResponse<AttendanceStatisticsDto>.SuccessResponse(
                stats, "Attendance statistics retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<AttendanceStatisticsDto>.ErrorResponse(
                $"Error calculating statistics: {ex.Message}", 500);
        }
    }

    /// <summary>
    /// Export attendance list (CSV)
    /// </summary>
    public async Task<ApiResponse<byte[]>> ExportAttendanceListAsync(string eventId)
    {
        try
        {
            var response = await GetEventAttendanceAsync(eventId);

            if (!response.Success)
            {
                return ApiResponse<byte[]>.ErrorResponse(
                    response.Message, response.StatusCode);
            }

            var csv = new System.Text.StringBuilder();
            csv.AppendLine(
                "Registration ID,Event ID,Check-in Time,Method,Checked By,Valid");

            foreach (var a in response.Data!)
            {
                csv.AppendLine(
                    $"{a.RegistrationId},{a.EventId}," +
                    $"{a.CheckInTime:yyyy-MM-dd HH:mm:ss}," +
                    $"{a.CheckInMethod},{a.CheckedInBy},{a.IsValid}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());

            return ApiResponse<byte[]>.SuccessResponse(bytes, "CSV exported successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<byte[]>.ErrorResponse(
                $"Error exporting: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // ✅ Update Registration HasAttended = true after check-in
    // ══════════════════════════════════════════════════════════
    private async Task UpdateRegistrationAttendanceAsync(string registrationId)
    {
        try
        {
            var registrationsSheetName = _config.Sheets.Registrations;

            var rowIndex = await _sheetsService.FindRowByIdAsync(
                registrationsSheetName, registrationId);

            if (rowIndex == -1)
            {
                Console.WriteLine(
                    $"[AttendanceService] Registration not found in sheet: {registrationId}");
                return;
            }

            var row = await _sheetsService.GetRowAsync(registrationsSheetName, rowIndex);
            if (row == null)
            {
                Console.WriteLine(
                    $"[AttendanceService] Row is null for registration: {registrationId}");
                return;
            }

            var registration = RegistrationMapper.FromSheetRow(row);

            registration.HasAttended = true;
            registration.CheckInTime = DateTime.UtcNow;
            registration.UpdatedAt = DateTime.UtcNow;

            var updatedRow = RegistrationMapper.ToSheetRow(registration);

            await _sheetsService.UpdateRowAsync(
                registrationsSheetName, rowIndex, updatedRow);

            Console.WriteLine(
                $"[AttendanceService] HasAttended updated for: {registrationId}");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"[AttendanceService] Failed to update HasAttended: {ex.Message}");
        }
    }
}