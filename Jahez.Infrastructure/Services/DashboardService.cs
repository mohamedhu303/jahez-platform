using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Dashboard;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Enums;
using Jahez.Infrastructure.Configuration;
using Jahez.Infrastructure.Mappers;
using Microsoft.Extensions.Options;

namespace Jahez.Infrastructure.Services;

/// <summary>
/// Dashboard service implementation
/// Provides analytics and statistics for admin dashboard
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly GoogleSheetsConfig _config;

    public DashboardService(
        IGoogleSheetsService sheetsService,
        IOptions<GoogleSheetsConfig> config)
    {
        _sheetsService = sheetsService;
        _config = config.Value;
    }

    /// <summary>
    /// Get comprehensive dashboard statistics
    /// </summary>
    public async Task<ApiResponse<DashboardStatsDto>> GetDashboardStatsAsync()
    {
        try
        {
            var stats = new DashboardStatsDto();

            // Get Events Statistics
            await CalculateEventStatsAsync(stats);

            // Get Registration Statistics
            await CalculateRegistrationStatsAsync(stats);

            // Get Speaker Statistics
            await CalculateSpeakerStatsAsync(stats);

            // Get Attendance Statistics
            await CalculateAttendanceStatsAsync(stats);

            return ApiResponse<DashboardStatsDto>.SuccessResponse(
                stats,
                "Dashboard statistics retrieved successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<DashboardStatsDto>.ErrorResponse(
                $"Error retrieving dashboard stats: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Calculate event statistics
    /// </summary>
    private async Task CalculateEventStatsAsync(DashboardStatsDto stats)
    {
        var rows = await _sheetsService.ReadSheetAsync(_config.Sheets.Events);
        var dataRows = rows.Skip(1).ToList();

        if (!dataRows.Any()) return;

        var events = dataRows.Select(EventMapper.FromSheetRow).ToList();

        stats.TotalEvents = events.Count;
        stats.PublishedEvents = events.Count(e => e.Status == EventStatus.Published);
        stats.DraftEvents = events.Count(e => e.Status == EventStatus.Draft);
        stats.CompletedEvents = events.Count(e => e.Status == EventStatus.Completed);
        stats.UpcomingEvents = events.Count(e =>
            e.Status == EventStatus.Published &&
            e.EventDate >= DateTime.UtcNow.Date);
        stats.OnlineEvents = events.Count(e => e.Type == EventType.Online);
        stats.OfflineEvents = events.Count(e => e.Type == EventType.Offline);
    }

    /// <summary>
    /// Calculate registration statistics
    /// </summary>
    private async Task CalculateRegistrationStatsAsync(DashboardStatsDto stats)
    {
        var rows = await _sheetsService.ReadSheetAsync(_config.Sheets.Registrations);
        var dataRows = rows.Skip(1).ToList();

        if (!dataRows.Any()) return;

        var registrations = dataRows.Select(RegistrationMapper.FromSheetRow).ToList();

        stats.TotalRegistrations = registrations.Count;
        stats.ConfirmedRegistrations = registrations.Count(r =>
            r.Status == RegistrationStatus.Confirmed ||
            r.Status == RegistrationStatus.Paid);
        stats.PendingRegistrations = registrations.Count(r =>
            r.Status == RegistrationStatus.Pending);
        stats.PaidRegistrations = registrations.Count(r => r.IsPaid);

        // Calculate revenue (assuming event prices are stored)
        stats.TotalRevenue = registrations
            .Where(r => r.IsPaid)
            .Count() * 0; // TODO: Get actual event prices

        // Recent activity
        var today = DateTime.UtcNow.Date;
        var thisWeek = today.AddDays(-7);
        var thisMonth = today.AddMonths(-1);

        stats.RegistrationsToday = registrations.Count(r =>
            r.RegistrationTime.Date == today);
        stats.RegistrationsThisWeek = registrations.Count(r =>
            r.RegistrationTime >= thisWeek);
        stats.RegistrationsThisMonth = registrations.Count(r =>
            r.RegistrationTime >= thisMonth);
    }

    /// <summary>
    /// Calculate speaker statistics
    /// </summary>
    private async Task CalculateSpeakerStatsAsync(DashboardStatsDto stats)
    {
        var rows = await _sheetsService.ReadSheetAsync(_config.Sheets.Speakers);
        var dataRows = rows.Skip(1).ToList();

        if (!dataRows.Any()) return;

        var speakers = dataRows.Select(SpeakerMapper.FromSheetRow).ToList();

        stats.TotalSpeakers = speakers.Count(s => s.IsActive);
        stats.FeaturedSpeakers = speakers.Count(s => s.IsActive && s.IsFeatured);
    }

    /// <summary>
    /// Calculate attendance statistics
    /// </summary>
    private async Task CalculateAttendanceStatsAsync(DashboardStatsDto stats)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync("Attendance");
            var dataRows = rows.Skip(1).ToList();

            if (!dataRows.Any())
            {
                stats.TotalAttendees = 0;
                stats.AverageAttendanceRate = 0;
                return;
            }

            var attendances = dataRows.Select(AttendanceMapper.FromSheetRow).ToList();

            stats.TotalAttendees = attendances.Count(a => a.IsValid);

            // Calculate average attendance rate
            if (stats.TotalRegistrations > 0)
            {
                stats.AverageAttendanceRate =
                    (double)stats.TotalAttendees / stats.TotalRegistrations * 100;
            }
        }
        catch
        {
            // Attendance sheet might not exist yet
            stats.TotalAttendees = 0;
            stats.AverageAttendanceRate = 0;
        }
    }
}